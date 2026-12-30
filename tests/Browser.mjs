// Run with node tests/Browser.mjs <path-to-chrome> from the project directory.
import { createServer } from 'node:http';
import { spawn } from 'node:child_process';
import { readFileSync, mkdtempSync, mkdirSync, writeFileSync } from 'node:fs';
import { resolve } from 'node:path';
import assert from 'node:assert/strict';

if (!process.argv[2]) throw Error('Provide the path to Chrome.');
mkdirSync('artifacts', { recursive:true });
const profile = mkdtempSync(resolve('artifacts/chrome-'));
const module = readFileSync('integrations/web/cluetape.mjs');
const server = createServer((req,res) => {
  if (req.url === '/cluetape.mjs') {
    res.setHeader('content-type','text/javascript');
    return res.end(module);
  }
  if (req.url !== '/') {
    res.statusCode = req.url.startsWith('/missing') ? 503 : 204;
    return res.end();
  }
  res.setHeader('content-type','text/html');
  res.end(`<!doctype html><button data-review="Save">Test</button><pre></pre>
  <script type="module">
    import { startReview } from './cluetape.mjs';
    const trace = startReview({ consoleLevels:true, network:true });
    document.querySelector('button').click();
    console.warn("PRIVATE");
    await fetch('/missing?q=PRIVATE');
    await new Promise(resolve => {
      const xhr = new XMLHttpRequest();
      xhr.open('GET','/ok?q=PRIVATE');
      xhr.onloadend = resolve;
      xhr.send();
    });
    console.error("PRIVATE");
    setTimeout(() => document.querySelector('pre').textContent = JSON.stringify(trace.stop()), 350);
  </script>`);
});
await new Promise(r => server.listen(0,'127.0.0.1',r));
try {
  const child = spawn(process.argv[2],['--headless','--disable-gpu','--mute-audio','--disable-background-networking','--no-first-run',
    '--disable-sync','--no-default-browser-check','--user-data-dir='+profile,'--virtual-time-budget=5000',
    '--dump-dom','http://127.0.0.1:'+server.address().port+'/'],{ windowsHide:true,timeout:25000 });
  child.stderr.resume();
  let output='';
  child.stdout.on('data', chunk => output+=chunk);
  const code = await new Promise((ok,fail) => { child.on('error',fail); child.on('close',ok); });
  assert.equal(code,0);
  const raw = output.match(/<pre>([^<]+)<\/pre>/)?.[1];
  assert.ok(raw && !raw.includes('PRIVATE'));
  const {events} = JSON.parse(raw);
  assert.ok(events.some(e => e.kind === 'click' && e.label === 'Save'));
  assert.ok(events.some(e => e.kind === 'consoleError') && events.some(e => e.kind === 'consoleWarn'));
  assert.ok(events.some(e => e.kind === 'fetch' && e.status === 503));
  assert.ok(events.some(e => e.kind === 'xhr' && e.status === 204));
  writeFileSync('artifacts/browser-trace.json',raw);
  console.log('PASS · Chrome, click, console, fetch 503 and XHR 204 without text or URLs');
} finally { server.close(); }
