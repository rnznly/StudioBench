// Validate the contracts as published in the vault, including the standalone YAML mirrors.
const assert = require("node:assert/strict");
const fs = require("node:fs");
const path = require("node:path");
const yaml = require("js-yaml");
const Ajv2020 = require("ajv/dist/2020").default;
const addFormats = require("ajv-formats");

const contracts = path.join(__dirname, "..", "Contracts");

function blocks(file, language) {
  const text = fs.readFileSync(file, "utf8").replace(/\r\n/g, "\n");
  const fence = "\x60\x60\x60";
  const pattern = new RegExp("^" + fence + language + "[ \\t]*\\n([\\s\\S]*?)^" + fence + "[ \\t]*$", "gm");
  return [...text.matchAll(pattern)].map(match => match[1].trim());
}

function singleBlock(file, language) {
  const found = blocks(file, language);
  assert.equal(found.length, 1, file);
  return found[0];
}

function checkReferences(value, document) {
  if (!value || typeof value !== "object") return;
  if (value.$ref) {
    assert.ok(value.$ref.startsWith("#/"), value.$ref);
    const target = value.$ref.slice(2).split("/").reduce(
      (node, token) => node?.[token.replace(/~1/g, "/").replace(/~0/g, "~")], document
    );
    assert.ok(target, "Unresolved reference " + value.$ref);
  }
  Object.values(value).forEach(child => checkReferences(child, document));
}

function checkOpenApi(file) {
  const body = singleBlock(file, "yaml");
  const spec = yaml.load(body);
  assert.equal(spec.openapi, "3.0.3", file);
  assert.ok(Object.keys(spec.paths).length, file);
  const ids = new Set();
  for (const [route, methods] of Object.entries(spec.paths)) {
    for (const [method, operation] of Object.entries(methods)) {
      if (method === "parameters") continue;
      assert.ok(operation.operationId && !ids.has(operation.operationId), method + " " + route);
      assert.ok(Object.keys(operation.responses).length, operation.operationId);
      ids.add(operation.operationId);
      const parameters = [...(methods.parameters || []), ...(operation.parameters || [])];
      for (const [, name] of route.matchAll(/\{([^}]+)\}/g)) {
        assert.ok(parameters.some(p => p.name === name && p.in === "path" && p.required), route + " " + name);
      }
    }
  }
  checkReferences(spec, spec);
  const mirror = file.replace(/\.md$/, ".yaml");
  if (fs.existsSync(mirror)) {
    assert.equal(fs.readFileSync(mirror, "utf8").replace(/^\uFEFF/, "").replace(/\r\n/g, "\n").trim(), body, mirror);
  }
  const invoice = spec.components.schemas.Invoice.properties;
  assert.equal(invoice.totalAmount.maximum, 99999999999.99);
  if (file.endsWith("openapi_stage_4.md")) {
    const invoiceNumber = new RegExp(invoice.invoiceNumber.pattern);
    assert.ok(invoiceNumber.test("INV-2026-001"), "BT-FMT-01");
    assert.ok(invoiceNumber.test("INV-2026-1000"), "BT-FMT-01");
    assert.equal(invoiceNumber.test("INV-26-01"), false, "BT-FMT-01");
  }
  console.log(path.relative(contracts, file) + " · " + ids.size + " operations");
}

function checkEvents(directory, suffix) {
  const note = path.join(directory, "events_schema" + suffix + ".md");
  const schema = JSON.parse(singleBlock(note, "json"));
  const ajv = new Ajv2020({ strict: false, multipleOfPrecision: 10 });
  addFormats(ajv);
  const validate = ajv.compile(schema);
  const examples = blocks(path.join(directory, "examples" + suffix + ".md"), "json")
    .map(text => JSON.parse(text)).filter(example => example.eventType);
  assert.ok(examples.length, note);
  for (const example of examples) {
    assert.ok(validate(example), example.eventType + " in " + note + " " + JSON.stringify(validate.errors));
  }
  // Exercise the same valid payment and its invalid variants at each cumulative stage.
  const payment = blocks(path.join(contracts, "Stage 1", "examples.md"), "json")
    .map(text => JSON.parse(text)).find(example => example.eventType === "invoice.payment.recorded");
  payment.schemaVersion = schema.properties.schemaVersion.const;
  assert.ok(validate(payment), "Published payment rejected in " + note);
  assert.equal(validate({ ...payment, source: "ClientService" }), false, note);
  const { paymentId, ...incomplete } = payment.payload;
  assert.equal(validate({ ...payment, payload: incomplete }), false, "Missing paymentId in " + note);
  assert.equal(validate({ ...payment, payload: { ...payment.payload, amountPaid: 0 } }), false, note);
  const catalog = schema.properties.eventType.enum;
  assert.deepEqual(schema.oneOf.map(rule => rule.properties.eventType.const).sort(), [...catalog].sort());
  const allowedSources = schema.properties.source.enum;
  const eventNote = fs.readFileSync(path.join(directory, "events" + suffix + ".md"), "utf8");
  const producerColumn = suffix ? 3 : 2;
  const producers = new Map();
  for (const line of eventNote.split(/\r?\n/)) {
    const cells = line.split("|");
    const event = cells[1]?.trim().match(/^`([\w.]+)`$/);
    const producer = cells[producerColumn]?.trim().match(/^`(\w+)`/);
    if (event && producer && allowedSources.includes(producer[1])) producers.set(event[1], producer[1]);
  }
  assert.equal(producers.size, catalog.length, note);
  for (const rule of schema.oneOf) {
    const { eventType, source, payload } = rule.properties;
    assert.equal(source.const, producers.get(eventType.const), eventType.const);
    assert.ok(payload.required.length && payload.required.every(key => payload.properties[key]), eventType.const);
    const probe = { ...examples[0], eventType: eventType.const, source: source.const, payload: {} };
    assert.equal(validate(probe), false, eventType.const + " accepted an empty payload");
  }
  for (const example of examples) {
    const wrongSource = allowedSources.find(source => source !== example.source);
    assert.equal(validate({ ...example, source: wrongSource }), false, example.eventType + " accepted the wrong producer");
  }
  console.log(path.basename(directory) + " · " + catalog.length + " event contracts");
}

for (const stage of [1, 2, 3, 4]) {
  const directory = path.join(contracts, "Stage " + stage);
  const suffix = stage === 1 ? "" : "_stage_" + stage;
  checkOpenApi(path.join(directory, "openapi" + suffix + ".md"));
  checkEvents(directory, suffix);
}
for (const slice of ["P2A", "P2B"]) {
  checkOpenApi(path.join(contracts, "Phase 2", slice, slice.toLowerCase() + "_openapi.md"));
}
