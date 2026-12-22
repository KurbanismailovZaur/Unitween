import fs from 'node:fs';
import { strict as assert } from 'node:assert';

const bins = new Map();
const gc = new Map();
let cpuFiles = 0, gcFiles = 0;
const modes = ['project', 'recycle', 'fast'];
const cases = ['Float', 'Virtual', 'Move', 'Fade', 'Chain', 'Parallel', 'Await', 'Linked', 'EasedMove', 'Panel', 'Cancellable'];
const phases = ['create', 'start', 'update', 'finish', 'kill'];
const files = process.argv.slice(2);
assert(files.length > 0, 'Pass one or more samples.csv paths');
for (const file of files) {
    const [header, ...rows] = fs.readFileSync(file, 'utf8').trim().split(/\r?\n/);
    assert.equal(header, 'mode,engine,scenario,roots,sample,stage,ms,events');
    const memory = !rows[0].endsWith(',');
    if (memory) gcFiles++; else cpuFiles++;
    const samples = memory ? 5 : 25;
    const series = memory ? gc : bins;
    const seen = new Set();
    for (const row of rows) {
        const [mode, engine, scenario, count, sample, phase, ms, events] = row.split(',');
        const key = [mode, scenario, phase, engine].join('/');
        assert.ok(!seen.has(key + sample), 'Duplicate: ' + key + sample);
        seen.add(key + sample);
        assert.equal(+count, ['Chain', 'Parallel'].includes(scenario) ? 256 : 2048);
        assert.ok(+ms > 0 && +events >= 0 && +sample >= 0 && +sample < samples);
        if (!series.has(key)) series.set(key, []);
        series.get(key).push([+ms, +events]);
    }
    assert.equal(seen.size, modes.length * cases.length * phases.length * 2 * samples);
}

function stats(key, engine) {
    const rows = bins.get(key + '/' + engine);
    assert.equal(rows.length, 25 * cpuFiles);
    const memory = gc.get(key + '/' + engine) ?? [];
    assert.equal(memory.length, 5 * gcFiles);
    const metric = (i, q, list = rows) => list.map(r => r[i]).sort((a,b) => a-b)[Math.ceil(list.length * q) - 1];
    return { ms: metric(0, .5), p95: metric(0, .95), events: metric(1, .5, memory),
        maxEvents: metric(1, 1, memory) };
}

const result = [];
for (const mode of modes)
for (const name of cases)
for (const phase of phases) {
    const key = [mode, name, phase].join('/');
    const ut = stats(key, 'Unitween'), dot = stats(key, 'DOTween');
    result.push({ mode, name, phase, ut, dot, speed: dot.ms / ut.ms });
}
if (process.env.JSON_OUTPUT) console.log(JSON.stringify(result));
else {
    for (const mode of modes) {
        console.log(mode, '| milliseconds per batch, update per step | speedup = DOTween / Unitween');
        for (const name of cases) {
            const row = result.filter(s => s.mode === mode && s.name === name);
            console.log(name.padEnd(9), row.map(s => s.phase + ' ' + s.ut.ms.toFixed(4) + '/' +
                s.dot.ms.toFixed(4) + ' (' + s.speed.toFixed(2) + 'x)').join('  '),
                gcFiles ? 'GC events ' + row.map(s => s.ut.events + '/' + s.dot.events).join(' ') : '');
        }
    }
}
