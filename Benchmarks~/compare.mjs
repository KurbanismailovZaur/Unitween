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
    const totals = new Map();
    for (const row of rows) {
        const [mode, engine, scenario, count, sample, phase, ms, events] = row.split(',');
        assert(modes.includes(mode) && cases.includes(scenario) && phases.includes(phase));
        assert(engine === 'Unitween' || engine === 'DOTween');
        assert.equal(events !== '', memory);
        const key = [mode, scenario, phase, engine].join('/');
        const trial = [mode, scenario, engine, sample].join('/');
        if (phase !== 'kill')
            totals.set(trial, (totals.get(trial) ?? 0) + +ms * (phase === 'update' ? 64 : 1));
        assert.ok(!seen.has(key + sample), 'Duplicate: ' + key + sample);
        seen.add(key + sample);
        assert.equal(+count, ['Chain', 'Parallel'].includes(scenario) ? 256 : 2048);
        assert.ok(+ms > 0 && +events >= 0 && +sample >= 0 && +sample < samples);
        if (!series.has(key)) series.set(key, []);
        series.get(key).push([+ms, +events]);
    }
    assert.equal(seen.size, modes.length * cases.length * phases.length * 2 * samples);
    if (!memory)
        for (const [trial, total] of totals) {
            const [mode, scenario, engine] = trial.split('/');
            const key = [mode, scenario, 'total', engine].join('/');
            if (!series.has(key)) series.set(key, []);
            series.get(key).push([total, 0]);
        }
}

function stats(key, engine) {
    const rows = bins.get(key + '/' + engine);
    assert.equal(rows.length, 25 * cpuFiles);
    const memory = gc.get(key + '/' + engine) ?? [];
    if (!key.endsWith('/total')) assert.equal(memory.length, 5 * gcFiles);
    const metric = (i, q, list = rows) => list.map(r => r[i]).sort((a,b) => a-b)[Math.ceil(list.length * q) - 1];
    return { ms: metric(0, .5), p95: metric(0, .95), events: metric(1, .5, memory),
        maxEvents: metric(1, 1, memory) };
}

const result = [];
for (const mode of modes)
for (const name of cases)
for (const phase of [...phases, 'total']) {
    const key = [mode, name, phase].join('/');
    const ut = stats(key, 'Unitween'), dot = stats(key, 'DOTween');
    result.push({ mode, name, phase, ut, dot, speed: dot.ms / ut.ms });
}
if (process.env.MARKDOWN) {
    console.log('# Benchmark results\n');
    console.log('Unitween 2.0.0 and DOTween 1.3.045 on Unity 6000.7.0f1. Windows x64, Mono, AMD Ryzen Threadripper 3990X. See the [method and workloads](../README.md).\n');
    console.log('Each time cell gives **Unitween / DOTween** in milliseconds. There are ' + (25 * cpuFiles) + ' CPU samples per cell. Values are medians, except for the update p95 column. Each update sample averages 64 ticks. Create includes Unitween Play(). Total is the median of the individual sums of creation, first tick, all 64 updates and completion. Kill belongs to a separate trial. A ratio above 1 means Unitween took less time.\n');
    for (const mode of modes) {
        console.log('## ' + mode + '\n');
        console.log('| Workload | Create | First tick | Update | Update p95 | Finish | Kill | Total | Total ratio |');
        console.log('| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: | ---: |');
        for (const name of cases) {
            const find = phase => result.find(s => s.mode === mode && s.name === name && s.phase === phase);
            const cell = (phase, key = 'ms') =>
                [find(phase).ut, find(phase).dot].map(m => m[key].toFixed(4)).join(' / ');
            console.log('| ' + [name, cell('create'), cell('start'), cell('update'), cell('update', 'p95'),
                cell('finish'), cell('kill'), cell('total'), find('total').speed.toFixed(2) + '×'].join(' | ') + ' |');
        }
        console.log();
    }
    if (gcFiles) {
        console.log('## Main-thread GC.Alloc events\n');
        console.log('Median event counts per batch across ' + (5 * gcFiles) + ' Development samples. Each cell gives Unitween / DOTween. Rows with zero events on both sides in every run are omitted.\n');
        console.log('| Workload | Stage | project | recycle | fast |');
        console.log('| --- | --- | ---: | ---: | ---: |');
        for (const name of cases) for (const phase of phases) {
            const rows = result.filter(s => s.name === name && s.phase === phase);
            if (rows.some(s => s.ut.maxEvents || s.dot.maxEvents))
                console.log('| ' + [name, phase, ...rows.map(s => s.ut.events + ' / ' + s.dot.events)].join(' | ') + ' |');
        }
    }
}
else if (process.env.JSON_OUTPUT) console.log(JSON.stringify(result));
else {
    for (const mode of modes) {
        console.log(mode, '| milliseconds per batch, update per step | speedup = DOTween / Unitween');
        for (const name of cases) {
            const row = result.filter(s => s.mode === mode && s.name === name);
            console.log(name.padEnd(9), row.map(s => s.phase + ' ' + s.ut.ms.toFixed(4) + '/' +
                s.dot.ms.toFixed(4) + ' (' + s.speed.toFixed(2) + 'x)').join('  '),
                gcFiles ? 'GC events ' + row.filter(s => s.phase !== 'total').map(s => s.ut.events + '/' + s.dot.events).join(' ') : '');
        }
    }
}
