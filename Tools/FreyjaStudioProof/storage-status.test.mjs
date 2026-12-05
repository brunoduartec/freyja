import { test } from "node:test";
import assert from "node:assert/strict";
import { persistentMount } from "./storage-status.mjs";

const info = (mount, type) => `36 35 98:0 /studio-data ${mount} rw,relatime - ${type} source rw\n29 1 0:30 / / rw - overlay overlay rw`;

test("spec 153: bind do host é persistente; tmpfs e ramfs não", () => {
  assert.equal(persistentMount(info("/studio-data", "fakeowner"), "/studio-data"), true);
  assert.equal(persistentMount(info("/studio-data", "virtiofs"), "/studio-data"), true);
  assert.equal(persistentMount(info("/studio-data", "tmpfs"), "/studio-data"), false);
  assert.equal(persistentMount(info("/studio-data", "ramfs"), "/studio-data"), false);
});

test("spec 153: sem mount próprio na pasta (camada do container) ou texto vazio não é persistente", () => {
  assert.equal(persistentMount(info("/outra", "ext4"), "/studio-data"), false);
  assert.equal(persistentMount("", "/studio-data"), false);
});
