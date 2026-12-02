import { spawn, type ChildProcess } from "node:child_process";
import { createServer } from "node:http";
import { createRequire } from "node:module";
import { MockApi } from "./mock-api";

export class TestServer {
  readonly api = new MockApi();
  private next?: ChildProcess;
  private output = "";
  baseUrl = "";

  async start() {
    const apiPort = await this.api.start();
    const probe = createServer();
    const port = await new Promise<number>((resolve, reject) => {
      probe.once("error", reject);
      probe.listen(0, "127.0.0.1", () => resolve((probe.address() as { port: number }).port));
    });
    await new Promise<void>((resolve, reject) => probe.close((error) => error ? reject(error) : resolve()));
    this.baseUrl = `http://127.0.0.1:${port}`;
    const nextBin = createRequire(`${process.cwd()}/package.json`).resolve("next/dist/bin/next");
    this.next = spawn(process.execPath, [nextBin, "start", "-p", String(port)], {
      cwd: process.cwd(),
      env: { ...process.env, NODE_ENV: "production", API_BASE_URL: `http://127.0.0.1:${apiPort}/api`, NEXT_TELEMETRY_DISABLED: "1" },
      stdio: ["ignore", "pipe", "pipe"],
    });
    this.next.stdout?.on("data", (data) => { this.output += data.toString(); });
    this.next.stderr?.on("data", (data) => { this.output += data.toString(); });
    for (let attempt = 0; attempt < 150; attempt++) {
      if (this.next.exitCode !== null) throw new Error(`Next exited: ${this.output}`);
      try {
        const response = await fetch(`${this.baseUrl}/login`);
        if (response.ok) return;
      } catch { /* server still starting */ }
      await new Promise((resolve) => setTimeout(resolve, 100));
    }
    throw new Error(`Next did not start: ${this.output}`);
  }

  async close() {
    if (this.next && this.next.exitCode === null) {
      const child = this.next;
      await new Promise<void>((resolve) => {
        child.once("exit", () => resolve());
        child.kill();
      });
    }
    await this.api.close();
  }
}
