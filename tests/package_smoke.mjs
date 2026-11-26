import assert from "node:assert/strict";
import { spawn } from "node:child_process";
import { once } from "node:events";
import { mkdir, readFile, readdir, realpath } from "node:fs/promises";
import { createServer } from "node:http";
import { resolve } from "node:path";

const [assemblyPath, assetsPath, scratchPath] = process.argv.slice(2);
const assembly = await realpath(assemblyPath);
const assets = JSON.parse((await readFile(assetsPath, "utf8")).replace(/^\uFEFF/, ""));
const packages = Object.keys(assets.libraries).map(entry => entry.split("/")[0].toLowerCase());
assert.equal(assets.libraries["OD.AI/0.1.0-preview.1"].type, "package");
assert.ok(packages.includes("ollamasharp"));
assert.ok(packages.every(name => !/microsoft\.agents|windowsdesktop|wpf/.test(name)));

const workingDirectory = resolve(scratchPath);
await mkdir(workingDirectory, { recursive: true });
assert.deepEqual(await readdir(workingDirectory), []);

const calls = [];
const server = createServer(async (request, response) => {
    let body = "";
    for await (const part of request) body += part;
    try {
        const payload = JSON.parse(body);
        calls.push({ url: request.url, method: request.method, payload });
        if (payload.model === "redirect-model") {
            response.writeHead(307, { Location: "/unexpected" });
            response.end();
            return;
        }

        response.writeHead(200, { "Content-Type": "application/json" });
        response.end(JSON.stringify({
            done: true,
            done_reason: "stop",
            message: { role: "assistant", content: "package fixture response" }
        }));
    } catch (error) {
        response.writeHead(400).end();
        calls.push({ error: error.message });
    }
});
server.listen(0, "127.0.0.1");
await once(server, "listening");
const endpoint = `http://127.0.0.1:${server.address().port}/`;

async function run(model) {
    const child = spawn("dotnet", [assembly, model, "fixture text", endpoint], {
        cwd: workingDirectory,
        windowsHide: true,
        env: { ...process.env, DOTNET_CLI_TELEMETRY_OPTOUT: "1" },
        timeout: 15_000
    });
    let stdout = "";
    let stderr = "";
    child.stdout.on("data", data => { stdout += data; });
    child.stderr.on("data", data => { stderr += data; });
    const [code] = await once(child, "close");
    return { code, stdout, stderr };
}

try {
    const complete = await run("probe-model");
    assert.equal(complete.code, 0, complete.stderr);
    assert.equal(complete.stdout.trim(), "package fixture response");
    const redirect = await run("redirect-model");
    assert.equal(redirect.code, 1, redirect.stderr);
    assert.match(redirect.stderr, /ProviderFailure/);
    assert.deepEqual(calls.map(call => [call.method, call.url, call.payload?.model, call.payload?.stream]), [
        ["POST", "/api/chat", "probe-model", false],
        ["POST", "/api/chat", "redirect-model", false]
    ]);
    assert.deepEqual(await readdir(workingDirectory), []);
    console.log("Package consumer: response, explicit models, redirect refusal, 2 chat requests, 0 working-directory writes.");
} finally {
    server.close();
}

