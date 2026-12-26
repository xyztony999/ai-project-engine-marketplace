#!/usr/bin/env node
'use strict';
// engine-cli — 引擎 profile 管理客户端（薄壳：参数解析 + 输出渲染，逻辑全在 lib/core.js）
// 退出码：0 = 无问题；1 = WARN；2 = FAIL；3 = 用法错误。
// main(argv, io) 可被测试/GUI 进程内调用；作为脚本执行时才 process.exit。

const core = require('../lib/core');
const { packAll } = require('../lib/pack');
const { t, initLang, resolveLang, normalizeLang } = require('../lib/i18n');

// USAGE 惰性求值：随当前语言取词（模块加载期冻结会导致 --lang en 输出中文——engine-i18n）
const usageText = () => t('cli.usage');

function parseArgs(argv) {
  const args = { command: null, name: null, root: null, out: null, target: 'all', stacks: null, withBusiness: null, json: false, version: false, force: false, yes: false, stackVersion: null, title: null, layers: null, requiresEnv: null, stackTarget: null, lang: null, apply: false, tag: false, set: null, feature: false, errors: [] };
  for (let i = 0; i < argv.length; i++) {
    const a = argv[i];
    if (a === '--json') args.json = true;
    else if (a === '--version') args.version = true;
    else if (a === '--force') args.force = true;
    else if (a === '--yes') args.yes = true;
    else if (a === '--apply') args.apply = true;
    else if (a === '--tag') args.tag = true;
    else if (a === '--feature') args.feature = true;
    else if (a === '--set') { const v = argv[++i]; if (!v) { args.errors.push(t('cli.args.setRequired')); break; } args.set = v; }
    else if (a === '--stack-version') { const v = argv[++i]; if (!v) { args.errors.push(t('cli.args.stackVersionRequired')); break; } args.stackVersion = v; }
    else if (a === '--lang') args.lang = argv[++i] ?? null;
    else if (a === '--target') args.target = argv[++i];
    else if (a === '--out') args.out = argv[++i];
    else if (a === '--title') { const v = argv[++i]; if (!v) { args.errors.push(t('cli.args.titleRequired')); break; } args.title = v; }
    else if (a === '--layers') { const v = argv[++i]; if (!v) { args.errors.push(t('cli.args.layersRequired')); break; } args.layers = v.split(',').map((s) => s.trim()).filter(Boolean); }
    else if (a === '--env') { const v = argv[++i]; if (!v) { args.errors.push(t('cli.args.envRequired')); break; } args.requiresEnv = v.split(',').map((s) => s.trim()).filter(Boolean); }
    else if (a === '--stacks') {
      const v = argv[++i];
      if (!v) { args.errors.push(t('cli.args.stacksRequired')); break; }
      args.stacks = v.split(',').map((s) => s.trim()).filter(Boolean);
    } else if (a === '--with') {
      const v = argv[++i];
      if (!v) { args.errors.push(t('cli.args.withRequired')); break; }
      args.withBusiness = v;
    } else if (a === '--root') {
      if (i + 1 >= argv.length) { args.errors.push(t('cli.args.rootRequired')); break; }
      args.root = argv[++i];
    } else if (a === 'help' || a === '--help' || a === '-h') args.command = 'help';
    else if (a.startsWith('--')) args.errors.push(t('cli.args.unknownOption', { n1: a }));
    else if (args.command === null) args.command = a;
    else if (args.name === null && (args.command === 'check' || args.command === 'use' || args.command === 'release')) args.name = a;
    else if (args.command === 'stack' && args.name === null) args.name = a; // stack <verb> [stackName]
    else if (args.command === 'stack' && args.stackTarget === null) args.stackTarget = a;
    else args.errors.push(t('cli.args.extraPositional', { n1: a }));
  }
  return args;
}

function mark(status) {
  return status === 'pass' ? '✓' : status === 'warn' ? '⚠' : '✗';
}

function renderList(data) {
  const lines = [];
  lines.push(`root: ${data.root}`);
  if (!data.profilesDirExists) {
    lines.push(t('cli.list.noProfilesDir'));
    return lines.join('\n');
  }
  lines.push(t('cli.list.activation', { n1: data.activation.active || t('cli.common.inactivePure'), n2: data.activation.stacks.join(', ') }));
  lines.push('');
  const nameW = Math.max(6, ...data.profiles.map((p) => p.name.length));
  const typeW = 10;
  const depW = 24;
  lines.push(`${'name'.padEnd(nameW)}  ${'type'.padEnd(typeW)}  ${'depends'.padEnd(depW)}  title`);
  for (const p of data.profiles) {
    const flags = p.active ? '*' : p.inStack ? '+' : ' ';
    const type = p.parseOk ? p.type : 'PARSE-ERR';
    const dep = p.depends.length ? p.depends.join(',') : '-';
    const title = p.parseOk ? p.title : p.parseError;
    const origin = p.origin === 'engine' ? '#' : ' ';
    lines.push(`${(flags + p.name).padEnd(nameW)}${origin} ${String(type).padEnd(typeW)}  ${dep.padEnd(depW)}  ${title}`);
  }
  lines.push('');
  lines.push(t('cli.list.legend'));
  return lines.join('\n');
}

function renderReport(report) {
  const lines = [];
  if (report.command === 'check') {
    lines.push(`engine-cli check · profile: ${report.profile.name}${report.profile.type ? ` (${report.profile.type})` : ''} · root: ${report.root}`);
    if (report.profile.chain && report.profile.chain.length) lines.push(t('cli.render.chain', { n1: report.profile.chain.join(' → ') }));
  } else {
    lines.push(`engine-cli doctor · root: ${report.root}`);
    lines.push(t('cli.render.doctorState', { n1: report.activation.active || '∅', n2: report.activation.stacks.join(', '), n3: report.activation.recordCount }));
  }
  lines.push('');
  for (const c of report.checks) {
    lines.push(`[${mark(c.status)}] ${c.id} ${c.title}`);
    lines.push(`     ${c.detail}`);
  }
  lines.push('');
  const { pass, warn, fail } = report.summary;
  lines.push(t('cli.render.summary', { n1: pass, n2: warn, n3: fail, n4: report.verdict }));
  if (report.gate) lines.push(t('cli.render.gate', { n1: report.gate }));
  return lines.join('\n');
}

function renderAction(report) {
  const lines = [];
  if (report.command === 'use' || report.command === 'activate') {
    const comboTxt = report.combo
      ? t('cli.render.combo', { n1: report.combo.business || '∅', n2: (report.combo.stacks || []).join(', ') })
      : `profile: ${report.profile.name}`;
    lines.push(`engine-cli ${report.command} · ${comboTxt} · root: ${report.root}`);
    if (report.profile && report.profile.chain && report.profile.chain.length) lines.push(t('cli.render.chain', { n1: report.profile.chain.join(' → ') }));
    lines.push(t('cli.action.status', { n1: report.status, n2: report.mode ? t('cli.action.mountMode', { n1: report.mode }) : '' }));
    if (report.reason) lines.push(t('cli.render.reason', { n1: report.reason }));
    if (report.checkSummary) {
      const { pass, warn, fail } = report.checkSummary;
      lines.push(t('cli.render.gateCheck', { n1: pass, n2: warn, n3: fail }));
    }
    if (Array.isArray(report.mounts)) {
      lines.push('');
      lines.push(t('cli.render.mountsCount', { n1: report.mounts.length }));
      for (const m of report.mounts) lines.push(`  ${m}`);
    }
    if (report.overrides && report.overrides.length) {
      lines.push('');
      lines.push(t('cli.action.overridesTitle'));
      for (const o of report.overrides) lines.push(`  ${o.dst}: ${o.from} → ${o.to}`);
    }
    if (report.cleaned) lines.push(t('cli.action.cleaned', { n1: report.cleaned }));
    if (report.claudemd) lines.push(t('cli.action.claudemd', { n1: report.claudemd === 'created' ? t('cli.common.created') : t('cli.common.rewritten') }));
    if (report.warns && report.warns.length) {
      lines.push('');
      lines.push(t('cli.action.warnsTitle'));
      for (const w of report.warns) lines.push(`  [${w.code}] ${w.msg}`);
    }
  } else if (report.command === 'off') {
    lines.push(`engine-cli off · root: ${report.root}`);
    lines.push(t('cli.off.status', { n1: report.status, n2: report.cleaned, n3: report.claudemd === 'created' ? t('cli.common.created') : t('cli.common.rewritten') }));
  } else {
    lines.push(`engine-cli sync · root: ${report.root}`);
    lines.push(t('cli.sync.status', { n1: report.status }));
    if (report.updated !== undefined) lines.push(t('cli.sync.result', { n1: report.updated, n2: report.changed, n3: report.symlinkChecked || 0, n4: report.relinked || 0 }));
    if (report.unchanged) lines.push(t('cli.sync.unchanged', { n1: report.unchanged }));
    if (report.skipped) {
      lines.push(t('cli.sync.skipped', { n1: report.skipped }));
      for (const src of report.missing) lines.push(`  ${src}`);
    }
  }
  if (report.note) lines.push(report.note);
  return lines.join('\n');
}

const STACK_EXIT_2 = new Set(['E-STK-11', 'E-STK-12', 'E-STK-13', 'E-STK-14']);

function stackExitCode(code) {
  if (STACK_EXIT_2.has(code)) return 2;
  if (/^E-STK-\d+$/.test(code || '')) return 3;
  return 3;
}

function emitStackError(args, verb, e, err, out) {
  const code = e && e.code ? String(e.code) : null;
  let message = (e && e.message) || String(e);
  let errText = message;
  let exit;
  if (/^E-STK-\d+$/.test(code || '')) {
    if (!message.startsWith(`${code} `)) errText = `${code} ${message}`;
    exit = stackExitCode(code);
  } else if (e instanceof core.RootError || e instanceof core.CheckUsageError) {
    exit = 3;
  } else {
    message = t('cli.err.stack', { n1: verb, n2: message });
    errText = message;
    exit = 2;
  }
  if (args.json) {
    out(JSON.stringify({
      ok: false,
      error: { code: code || (e instanceof core.RootError ? 'E-STK-ROOT' : 'E-STK-ERR'), message },
    }, null, 2));
  } else {
    err(errText);
  }
  return exit;
}

function renderStackReport(report, args, verb, out) {
  if (args.json) {
    out(JSON.stringify(report, null, 2));
    return report.status === 'refused' ? 2 : 0;
  }
  if (report.status === 'refused') {
    out(JSON.stringify(report, null, 2));
    return 2;
  }
  const lines = [];
  if (verb === 'list') {
    lines.push(`engine-cli stack list · root: ${report.root || '∅'}` + (report.engineRoot ? t('cli.stack.engineRoot', { n1: report.engineRoot }) : ''));
    lines.push(t('cli.stack.listState', { n1: report.activation.active || '∅', n2: report.activation.stacks.join(', ') }));
    lines.push('');
    for (const s of report.stacks) {
      const mark = s.location === 'library' ? '+' : s.location === 'legacy' ? '#' : ' ';
      lines.push(t('cli.stack.row', {
        n1: mark,
        n2: String(s.name).padEnd(20),
        n3: (s.layers || []).join(','),
        n4: ` · ${s.source}`,
        n5: s.inChain ? t('cli.stack.inChain', { n1: s.inChain }) : '',
        n6: s.ok ? '' : t('cli.stack.manifestError', { n1: s.error }),
      }));
    }
    lines.push('', t('cli.stack.legend'));
  } else if (verb === 'search') {
    lines.push(`engine-cli stack search · ${report.stacks.length} · ${report.repo}${report.query ? ` · ${report.query}` : ''}`);
    for (const s of report.stacks) {
      lines.push(`${s.installed ? '*' : ' '} ${String(s.name).padEnd(20)} ${s.version} ${s.tier} ${s.author}${s.updateAvailable ? ' (update)' : ''}`);
    }
  } else if (verb === 'install') {
    if (report.status === 'installed') lines.push(t('cli.stack.installed', { n1: report.name, n2: report.version }));
    else if (report.status === 'already-installed') lines.push(t('cli.stack.alreadyInstalled', { n1: report.name, n2: report.version }));
    else if (report.usedBy && report.usedBy.length) lines.push(t('cli.stack.updatedInUse', { n1: report.name, n2: report.version, n3: report.usedBy.length }));
    else lines.push(t('cli.stack.updated', { n1: report.name, n2: report.version }));
  } else if (verb === 'update') {
    if (report.name) {
      if (report.status === 'up-to-date') lines.push(t('cli.stack.upToDate', { n1: report.name, n2: report.version }));
      else if (report.usedBy && report.usedBy.length) lines.push(t('cli.stack.updatedInUse', { n1: report.name, n2: report.to, n3: report.usedBy.length }));
      else lines.push(t('cli.stack.updated', { n1: report.name, n2: report.to }));
    } else {
      lines.push(`engine-cli stack update · ${report.status}`);
      for (const r of report.results || []) lines.push(`  ${r.name}: ${r.status}${r.version ? ` ${r.version}` : ''}`);
    }
  } else if (verb === 'remove' || verb === 'forget') {
    lines.push(t('cli.stack.removed', { n1: report.name, n2: report.source }));
    if (report.deprecatedNote) lines.push(report.deprecatedNote);
  } else if (verb === 'scaffold') {
    lines.push(`engine-cli stack scaffold · ${report.status} · ${report.name} · ${report.dir}`);
    lines.push(t('cli.render.gateCheck', { n1: report.check.summary.pass, n2: report.check.summary.warn, n3: report.check.summary.fail }));
    if (report.next) lines.push(report.next);
  } else if (verb === 'adopt') {
    lines.push(`engine-cli stack adopt · ${report.status} · ${report.name} → ${report.movedTo}`);
    lines.push(t('cli.render.gateCheck', { n1: report.check.summary.pass, n2: report.check.summary.warn, n3: report.check.summary.fail }));
    if (report.next) lines.push(report.next);
  }
  if (report.warnings && report.warnings.length) {
    lines.push('', t('cli.action.warnsTitle'));
    for (const w of report.warnings) lines.push(`  [${w.code || w.why || 'W'}] ${w.message || w.why || ''}`);
  }
  if (report.recovery && Array.isArray(report.recovery.actions) && report.recovery.actions.length) {
    lines.push(t('cli.stack.recovery', { n1: report.recovery.actions.map((a) => `${a.action}:${a.name}`).join(', ') }));
  }
  out(lines.join('\n'));
  return 0;
}

function main(argv, io) {
  const out = (io && io.out) || ((s) => console.log(s));
  const err = (io && io.err) || ((s) => console.error(s));
  const args = parseArgs(argv);
  // 语言接管（engine-i18n 02 §3）：--lang 旗标显式优先；无效值按用法错误（退出码 3），
  // 报错串用当前语言（真实进程=环境链已由脚本入口初始化；进程内调用=默认 zh-CN 钉扎）。
  if (args.lang !== null) {
    if (normalizeLang(args.lang)) initLang(args.lang);
    else { err(t('cli.args.langInvalid', { n1: args.lang }) + '\n\n' + usageText()); return 3; }
  }
  if (args.errors.length) {
    const msg = args.errors.join('\n');
    if (args.command === 'stack' && args.json) {
      out(JSON.stringify({ ok: false, error: { code: 'E-STK-USAGE', message: msg + '\n\n' + t('cli.stack.usage') } }, null, 2));
      return 3;
    }
    err(msg + '\n\n' + (args.command === 'stack' ? t('cli.stack.usage') : usageText()));
    return 3;
  }
  if (args.version) {
    out(require('../package.json').version);
    return 0;
  }
  switch (args.command) {
    case null:
    case 'help':
      out(usageText());
      return 0;
    case 'list':
      try {
        out(args.json ? JSON.stringify(core.listProfiles(args.root), null, 2) : renderList(core.listProfiles(args.root)));
      } catch (e) {
        if (e instanceof core.RootError) { err(e.message); return 3; }
        throw e;
      }
      return 0;
    case 'doctor': {
      let report;
      try {
        report = core.doctor(args.root);
      } catch (e) {
        if (e instanceof core.RootError) { err(e.message); return 3; }
        err(t('cli.err.doctor', { n1: e.message }));
        return 2;
      }
      out(args.json ? JSON.stringify(report, null, 2) : renderReport(report));
      return report.verdict === 'FAIL' ? 2 : report.verdict === 'WARN' ? 1 : 0;
    }
    case 'check': {
      let report;
      try {
        report = core.checkProfile(args.root, args.name);
      } catch (e) {
        if (e instanceof core.RootError || e instanceof core.CheckUsageError) { err(e.message); return 3; }
        err(t('cli.err.check', { n1: e.message }));
        return 2;
      }
      out(args.json ? JSON.stringify(report, null, 2) : renderReport(report));
      return report.verdict === 'FAIL' ? 2 : report.verdict === 'WARN' ? 1 : 0;
    }
    case 'use':
    case 'off':
    case 'sync': {
      let report;
      try {
        if (args.command === 'use') {
          // 组合激活形态：use --stacks a,b [--with <business>]；无 --stacks 时为业务直选（历史形态）
          report = args.stacks !== null
            ? core.activateCombo(args.root, { business: args.withBusiness || null, stacks: args.stacks })
            : core.useProfile(args.root, args.name);
        } else if (args.command === 'off') report = core.offProfile(args.root);
        else report = core.syncMounts(args.root);
      } catch (e) {
        if (e instanceof core.RootError || e instanceof core.CheckUsageError) { err(e.message); return 3; }
        err(t('cli.err.command', { n1: args.command, n2: e.message }));
        return 2;
      }
      out(args.json ? JSON.stringify(report, null, 2) : renderAction(report));
      // partial = 有挂载因源缺失被跳过（目标未动），按 FAIL 退出，交给调用方处理
      return report.status === 'refused' || report.status === 'partial' ? 2 : 0;
    }
    case 'doccenter': {
      const { runDocCenter } = require('../lib/doccenter');
      let report;
      try {
        report = runDocCenter(args.root, { name: args.name, force: args.force });
      } catch (e) {
        if (e instanceof core.RootError || e instanceof core.CheckUsageError) { err(e.message); return 3; }
        err(t('cli.err.doccenter', { n1: e.message }));
        return 2;
      }
      if (args.json) out(JSON.stringify(report, null, 2));
      else {
        const map = {
          written: t('cli.doccenter.written', { n1: report.file, n2: report.domains, n3: report.level }),
          'hand-edited': t('cli.doccenter.handEdited', { n1: report.file }),
          'not-synthesizable': t('cli.doccenter.notSynthesizable', { n1: report.level }),
          'no-active': t('cli.doccenter.noActive'),
          'write-failed': t('cli.doccenter.writeFailed', { n1: report.error }),
        };
        out([`engine-cli doccenter · root: ${report.root} · profile: ${report.profile ?? '—'}`, map[report.status] || report.status].join('\n'));
      }
      return report.verdict === 'FAIL' ? 2 : report.verdict === 'WARN' ? 1 : 0;
    }
    case 'stack': {
      const stackLib = require('../lib/stack');
      const rawVerb = args.name;
      const verbAlias = { delete: 'remove', uninstall: 'remove' };
      const verb = verbAlias[rawVerb] || rawVerb;
      const known = ['list', 'search', 'install', 'update', 'remove', 'forget', 'scaffold', 'adopt'];
      if (!verb || !known.includes(verb)) {
        const msg = t('cli.stack.usage');
        if (args.json) out(JSON.stringify({ ok: false, error: { code: 'E-STK-USAGE', message: msg } }, null, 2));
        else err(msg);
        return 3;
      }
      const finish = (report) => renderStackReport(report, args, verb, out);
      const fail = (e) => emitStackError(args, verb, e, err, out);
      let result;
      try {
        if (verb === 'list') result = finish(stackLib.stackList({ root: args.root }));
        else if (verb === 'search') result = Promise.resolve(stackLib.stackSearch({ query: args.stackTarget, root: args.root })).then(finish, fail);
        else if (verb === 'install') result = Promise.resolve(stackLib.stackInstall({ name: args.stackTarget, stackVersion: args.stackVersion, root: args.root })).then(finish, fail);
        else if (verb === 'update') result = Promise.resolve(stackLib.stackUpdate({ name: args.stackTarget || null, root: args.root })).then(finish, fail);
        else if (verb === 'remove') result = finish(stackLib.stackRemove({ name: args.stackTarget, yes: args.yes, root: args.root }));
        else if (verb === 'forget') result = finish(stackLib.stackForget({ name: args.stackTarget, yes: args.yes, root: args.root }));
        else if (verb === 'scaffold') result = finish(stackLib.stackScaffold({ name: args.stackTarget, title: args.title, layers: args.layers, requiresEnv: args.requiresEnv }));
        else if (verb === 'adopt') result = finish(stackLib.stackAdopt({ name: args.stackTarget, root: args.root }));
      } catch (e) {
        result = fail(e);
      }
      return result;
    }
    case 'release': {
      const { planRelease, applyRelease, commitRelease } = require('../lib/release');
      if (args.tag && !args.apply) { err(t('cli.release.err.tagNeedsApply')); return 3; }
      if (args.name !== 'engine' && args.name !== 'client') { err(t('cli.release.err.line') + '\n\n' + t('cli.release.usage')); return 3; }
      let root;
      try { root = core.validateRoot(args.root); } catch (e) {
        if (e instanceof core.RootError) { err(e.message); return 3; }
        throw e;
      }
      const plan = planRelease(root, { line: args.name, set: args.set, feature: args.feature });
      if (!plan.ok) {
        switch (plan.code) {
          case 'notEngine': err(t('cli.release.err.notEngine', { n1: plan.detail })); return 2;
          case 'setInvalid': err(t('cli.release.err.setInvalid', { n1: plan.detail })); return 2;
          case 'monthEarlier': err(t('cli.release.err.monthEarlier', { n1: plan.detail.current, n2: plan.detail.today })); return 2;
          case 'mismatch': err(t('cli.release.err.mismatch', plan.detail)); return 2;
          case 'dirty': err(t('cli.release.err.dirty')); return 2;
          case 'tagExists': err(t('cli.release.err.tagExists', { n1: plan.detail })); return 2;
          default: err(t('cli.release.err.git', { n1: String(plan.detail || plan.code) })); return 2;
        }
      }
      const files = [...new Set(plan.edits.map((e) => e.file))];
      const lines = [
        t('cli.release.header', { n1: plan.line, n2: plan.root }),
        t('cli.release.plan', { n1: plan.current, n2: plan.next, n3: plan.tag }),
        t('cli.release.edits'),
        ...files.map((f) => `  ${f}`),
      ];
      if (!args.apply) {
        if (args.json) out(JSON.stringify({ ok: true, line: plan.line, root: plan.root, current: plan.current, next: plan.next, kind: plan.kind, tag: plan.tag, edits: plan.edits }, null, 2));
        else out(lines.concat(t('cli.release.dryRun')).join('\n'));
        return 0;
      }
      const applied = applyRelease(root, plan);
      if (!applied.ok) { err(t('cli.release.err.applyEdit', { n1: applied.detail.file, n2: applied.detail.find })); return 2; }
      const done = commitRelease(root, plan, { tag: args.tag });
      if (!done.ok) { err(t('cli.release.err.git', { n1: String(done.detail) })); return 2; }
      lines.push(t('cli.release.applied', { n1: applied.changed.length, n2: applied.changed.join(', ') }));
      lines.push(t('cli.release.committed', { n1: done.sha }));
      lines.push(done.tagged ? t('cli.release.tagged', { n1: done.tagged, n2: done.branch }) : t('cli.release.nextSteps', { n1: plan.tag }));
      if (args.json) out(JSON.stringify({ ok: true, line: plan.line, current: plan.current, next: plan.next, kind: plan.kind, tag: plan.tag, changed: applied.changed, sha: done.sha, branch: done.branch, tagged: done.tagged }, null, 2));
      else out(lines.join('\n'));
      return 0;
    }
    case 'pack': {
      const path = require('node:path');
      const root = core.validateRoot(args.root);
      const outRoot = path.resolve(args.out || path.join(root, 'dist', 'engine-plugin'));
      const targets = args.target === 'all' ? ['payload', 'zcode', 'claude', 'codex'] : [args.target];
      const report = packAll(root, outRoot, targets);
      if (args.json) out(JSON.stringify(report, null, 2));
      else {
        const lines = [t('cli.pack.header', { n1: root, n2: report.engineVersion }), t('cli.pack.output', { n1: outRoot })];
        for (const [k, v] of Object.entries(report.targets)) lines.push(t('cli.pack.target', { n1: k, n2: v.files, n3: v.dir }));
        if (report.market) lines.push(t('cli.pack.market', { n1: report.market.name, n2: outRoot, n3: require('node:path').sep }));
        lines.push(t('cli.pack.note'));
        out(lines.join('\n'));
      }
      return 0;
    }
    default:
      err(t('cli.err.unknownCommand', { n1: args.command, n2: usageText() }));
      return 3;
  }
}

module.exports = { main, usageText };

// 真实 CLI 进程：环境链接管语言（ENGINE_LANG > LC_ALL/LANG/LANGUAGE > Intl > zh-CN）；
// 进程内调用方（测试/GUI server）不走此入口——测试天然钉扎默认 zh-CN，server 自行 initLang(settings.lang)。
if (require.main === module) {
  initLang(resolveLang(process.env));
  Promise.resolve(main(process.argv.slice(2))).then((code) => process.exit(code));
}
