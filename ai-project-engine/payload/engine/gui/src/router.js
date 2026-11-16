// hash 路由（D-1：不引 vue-router，依赖最小化）
// #/ 列表 · #/add 添加项目 · #/project/:id 项目详情 · #/settings 设置 · #/stacks 技术栈列表 · #/stacks/:name 栈详情 · #/about 关于
// （#/doccenter 已删，08 返工③：客户端领域视图即唯一功能视图；栈详情页=frontend-design 交互重设计 2026-11-12）
import { reactive } from 'vue';

export const route = reactive({ view: 'list', projectId: null, stackName: null });

function parse() {
  const h = location.hash || '#/';
  let m = h.match(/^#\/project\/([0-9a-f]+)/);
  if (m) { route.view = 'project'; route.projectId = m[1]; route.stackName = null; return; }
  m = h.match(/^#\/stacks\/([a-z0-9-]+)/);
  if (m) { route.view = 'stack-detail'; route.stackName = m[1]; route.projectId = null; return; }
  if (h === '#/settings') { route.view = 'settings'; route.projectId = null; route.stackName = null; return; }
  if (h === '#/about') { route.view = 'about'; route.projectId = null; route.stackName = null; return; }
  if (h === '#/stacks') { route.view = 'stacks'; route.projectId = null; route.stackName = null; return; }
  if (h === '#/add') { route.view = 'add'; route.projectId = null; route.stackName = null; return; }
  route.view = 'list';
  route.projectId = null;
  route.stackName = null;
}

window.addEventListener('hashchange', parse);
parse();
