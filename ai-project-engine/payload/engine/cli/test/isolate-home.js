'use strict';
// CLI 测试 home 隔离：必须在 require bin/engine-cli、lib/stack 或 helper 之前加载
//（engine/gui/lib/registry.js 在模块加载时用 os.homedir() 快照注册表路径）。
const fs = require('node:fs');
const os = require('node:os');
const path = require('node:path');

const prevUserProfile = process.env.USERPROFILE;
const prevHome = process.env.HOME;
const home = fs.mkdtempSync(path.join(os.tmpdir(), 'engine-cli-home-'));
process.env.USERPROFILE = home;
process.env.HOME = home;

function restore() {
  if (prevUserProfile === undefined) delete process.env.USERPROFILE; else process.env.USERPROFILE = prevUserProfile;
  if (prevHome === undefined) delete process.env.HOME; else process.env.HOME = prevHome;
}

module.exports = { home, restore };
