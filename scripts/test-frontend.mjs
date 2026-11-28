import { spawn } from 'node:child_process'
import { mkdtemp, unlink, rmdir } from 'node:fs/promises'
import { tmpdir } from 'node:os'
import path from 'node:path'
import { fileURLToPath } from 'node:url'
import net from 'node:net'

const root = fileURLToPath(new URL('../', import.meta.url))
const frontend = path.join(root, 'frontend')
const api = path.join(root, 'src', 'BallastLane.Api')
const apiPort = Number(process.env.E2E_API_PORT ?? 5090)
const webPort = Number(process.env.E2E_WEB_PORT ?? 5180)
const apiUrl = 'http://127.0.0.1:' + apiPort
const webUrl = 'http://127.0.0.1:' + webPort
const temporary = await mkdtemp(path.join(tmpdir(), 'ballastlane-e2e-'))
const services = []
let serviceOutput = ''

function launch(command, args, cwd, env = process.env, service = false) {
  const child = spawn(command, args, { cwd, env, windowsHide: true, stdio: ['ignore', 'pipe', 'pipe'] })
  const exited = new Promise((resolve, reject) => {
    child.once('error', reject)
    child.once('exit', code => resolve(code ?? 1))
  })
  for (const stream of [child.stdout, child.stderr]) stream.on('data', data => {
    if (service) serviceOutput = (serviceOutput + data).slice(-20000)
    else process.stdout.write(data)
  })
  if (service) { services.push({ child, exited }); exited.catch(() => {}) }
  return { child, exited }
}
async function available(port) {
  await new Promise((resolve, reject) => {
    const server = net.createServer()
    server.once('error', () => reject(new Error('Port ' + port + ' is in use. Set E2E_API_PORT/E2E_WEB_PORT or stop that server.')))
    server.listen(port, '127.0.0.1', () => server.close(resolve))
  })
}
async function ready(url) {
  const deadline = Date.now() + 30_000
  while (Date.now() < deadline) {
    if (services.some(({ child }) => child.exitCode !== null)) throw new Error('A test server stopped.\n' + serviceOutput)
    try { if ((await fetch(url)).ok) return } catch { /* Wait for the local server. */ }
    await new Promise(resolve => setTimeout(resolve, 150))
  }
  throw new Error('Timed out waiting for ' + url + '\n' + serviceOutput)
}

try {
  await available(apiPort)
  await available(webPort)
  console.log('Building the backend for browser tests...')
  const build = launch('dotnet', ['build', path.join(root, 'BallastLane.TaskManager.sln'), '-c', 'Release'], root)
  if (await build.exited !== 0) throw new Error('Backend build failed.')
  launch('dotnet', [path.join(api, 'bin', 'Release', 'net10.0', 'BallastLane.Api.dll'), '--urls', apiUrl], api, {
    ...process.env, ASPNETCORE_ENVIRONMENT: 'Development',
    ConnectionStrings__DefaultConnection: 'Data Source=' + path.join(temporary, 'e2e.db') + ';Foreign Keys=True;Pooling=False',
  }, true)
  await ready(apiUrl + '/api/health')
  launch(process.execPath, [path.join(frontend, 'node_modules', 'vite', 'bin', 'vite.js'), '--host', '127.0.0.1', '--port', String(webPort)], frontend, {
    ...process.env, VITE_API_TARGET: apiUrl,
  }, true)
  await ready(webUrl)
  console.log('Running browser tests with an isolated temporary database...')
  const testEnvironment = { ...process.env, E2E_BASE_URL: webUrl, FORCE_COLOR: '0',
    ...(process.platform === 'win32' && !process.env.PLAYWRIGHT_CHANNEL ? { PLAYWRIGHT_CHANNEL: 'msedge' } : {}) }
  delete testEnvironment.NO_COLOR
  const run = launch(process.execPath, [path.join(frontend, 'node_modules', '@playwright', 'test', 'cli.js'), 'test', ...process.argv.slice(2)], frontend, testEnvironment)
  process.exitCode = await run.exited
} catch (error) {
  console.error(error)
  process.exitCode = 1
} finally {
  for (const { child, exited } of services.reverse()) {
    if (child.exitCode === null) child.kill()
    await exited.catch(() => {})
  }
  // Delete only the exact SQLite files created by this run; never recursively delete a computed directory.
  for (const suffix of ['', '-wal', '-shm']) {
    await unlink(path.join(temporary, 'e2e.db' + suffix)).catch(error => { if (error.code !== 'ENOENT') throw error })
  }
  await rmdir(temporary)
  console.log('Stopped test servers and removed the temporary database.')
}
