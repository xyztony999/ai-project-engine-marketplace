'use strict';
const { t } = require('../../cli/lib/i18n');
// scaffold.js — 孵化向导骨架模板（engine-gui-improvements 01 §2 / 02 §1.1）
// 独立仓直建：在目标目录一步生成 .claude/ + profiles/<name>/ + knowledge/ + workspace/ + CLAUDE.md。
// 全部模板内置、无外部依赖；D-W6：失败不删目录（本模块自身只在落盘前校验）。
// 安全：name 经 NAME_RE 白名单（[a-z0-9-]，无 ./\ 可构造穿越），写入前再做根边界断言。

const fs = require('node:fs');
const path = require('node:path');
const os = require('node:os');
const { spawnSync } = require('node:child_process');

const NAME_RE = /^[a-z][a-z0-9-]{1,31}$/;
const KNOWLEDGE_SECTIONS = ['business-concepts', 'design-decisions', 'service-pool', 'architecture-choices'];
// profile.yaml workspace.stages 键 ←→ 落盘目录（对齐 02-profile-spec 契约与既有孵化实录）
const STAGE_DIRS = [
  ['architecture', 'workspace/00-architecture'],
  ['prd', 'workspace/02-detailed/prd'],
  ['api', 'workspace/02-detailed/api'],
  ['interaction', 'workspace/02-detailed/interaction'],
  ['reports', 'workspace/05-reports'],
];
const CONVENTIONS = ['03-common-enums.md', '04-business-enum.md', '05-select-service-pool.md'];

// ---- 开源架子模板（engine-gui-project-opensource D-OS-11~D-OS-15）----
// 四份模板逐字取自设计定稿；{{…}} 在生成时单遍替换，<…> 是留给用户自己替换的占位符。
const OPEN_SOURCE_TAGLINE_FALLBACK = '（待补：用一句话说明这个项目做什么）';
// 许可证全文：与设计 D-OS-12 的代码块逐字节一致（LF、无 BOM、文件以一个换行结束）
const LICENSE_MIT_TEMPLATE = [
  "MIT License",
  "",
  "Copyright {{年份}} {{版权人}}",
  "",
  "Permission is hereby granted, free of charge, to any person obtaining a copy of this software and associated documentation files (the “Software”), to deal in the Software without restriction, including without limitation the rights to use, copy, modify, merge, publish, distribute, sublicense, and/or sell copies of the Software, and to permit persons to whom the Software is furnished to do so, subject to the following conditions:",
  "",
  "The above copyright notice and this permission notice shall be included in all copies or substantial portions of the Software.",
  "",
  "THE SOFTWARE IS PROVIDED “AS IS”, WITHOUT WARRANTY OF ANY KIND, EXPRESS OR IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY, FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM, OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE SOFTWARE.",
].join('\n') + '\n';

const LICENSE_APACHE_TEMPLATE = [
  "",
  "                                 Apache License",
  "                           Version 2.0, January 2004",
  "                        http://www.apache.org/licenses/",
  "",
  "   TERMS AND CONDITIONS FOR USE, REPRODUCTION, AND DISTRIBUTION",
  "",
  "   1. Definitions.",
  "",
  "      \"License\" shall mean the terms and conditions for use, reproduction,",
  "      and distribution as defined by Sections 1 through 9 of this document.",
  "",
  "      \"Licensor\" shall mean the copyright owner or entity authorized by",
  "      the copyright owner that is granting the License.",
  "",
  "      \"Legal Entity\" shall mean the union of the acting entity and all",
  "      other entities that control, are controlled by, or are under common",
  "      control with that entity. For the purposes of this definition,",
  "      \"control\" means (i) the power, direct or indirect, to cause the",
  "      direction or management of such entity, whether by contract or",
  "      otherwise, or (ii) ownership of fifty percent (50%) or more of the",
  "      outstanding shares, or (iii) beneficial ownership of such entity.",
  "",
  "      \"You\" (or \"Your\") shall mean an individual or Legal Entity",
  "      exercising permissions granted by this License.",
  "",
  "      \"Source\" form shall mean the preferred form for making modifications,",
  "      including but not limited to software source code, documentation",
  "      source, and configuration files.",
  "",
  "      \"Object\" form shall mean any form resulting from mechanical",
  "      transformation or translation of a Source form, including but",
  "      not limited to compiled object code, generated documentation,",
  "      and conversions to other media types.",
  "",
  "      \"Work\" shall mean the work of authorship, whether in Source or",
  "      Object form, made available under the License, as indicated by a",
  "      copyright notice that is included in or attached to the work",
  "      (an example is provided in the Appendix below).",
  "",
  "      \"Derivative Works\" shall mean any work, whether in Source or Object",
  "      form, that is based on (or derived from) the Work and for which the",
  "      editorial revisions, annotations, elaborations, or other modifications",
  "      represent, as a whole, an original work of authorship. For the purposes",
  "      of this License, Derivative Works shall not include works that remain",
  "      separable from, or merely link (or bind by name) to the interfaces of,",
  "      the Work and Derivative Works thereof.",
  "",
  "      \"Contribution\" shall mean any work of authorship, including",
  "      the original version of the Work and any modifications or additions",
  "      to that Work or Derivative Works thereof, that is intentionally",
  "      submitted to Licensor for inclusion in the Work by the copyright owner",
  "      or by an individual or Legal Entity authorized to submit on behalf of",
  "      the copyright owner. For the purposes of this definition, \"submitted\"",
  "      means any form of electronic, verbal, or written communication sent",
  "      to the Licensor or its representatives, including but not limited to",
  "      communication on electronic mailing lists, source code control systems,",
  "      and issue tracking systems that are managed by, or on behalf of, the",
  "      Licensor for the purpose of discussing and improving the Work, but",
  "      excluding communication that is conspicuously marked or otherwise",
  "      designated in writing by the copyright owner as \"Not a Contribution.\"",
  "",
  "      \"Contributor\" shall mean Licensor and any individual or Legal Entity",
  "      on behalf of whom a Contribution has been received by Licensor and",
  "      subsequently incorporated within the Work.",
  "",
  "   2. Grant of Copyright License. Subject to the terms and conditions of",
  "      this License, each Contributor hereby grants to You a perpetual,",
  "      worldwide, non-exclusive, no-charge, royalty-free, irrevocable",
  "      copyright license to reproduce, prepare Derivative Works of,",
  "      publicly display, publicly perform, sublicense, and distribute the",
  "      Work and such Derivative Works in Source or Object form.",
  "",
  "   3. Grant of Patent License. Subject to the terms and conditions of",
  "      this License, each Contributor hereby grants to You a perpetual,",
  "      worldwide, non-exclusive, no-charge, royalty-free, irrevocable",
  "      (except as stated in this section) patent license to make, have made,",
  "      use, offer to sell, sell, import, and otherwise transfer the Work,",
  "      where such license applies only to those patent claims licensable",
  "      by such Contributor that are necessarily infringed by their",
  "      Contribution(s) alone or by combination of their Contribution(s)",
  "      with the Work to which such Contribution(s) was submitted. If You",
  "      institute patent litigation against any entity (including a",
  "      cross-claim or counterclaim in a lawsuit) alleging that the Work",
  "      or a Contribution incorporated within the Work constitutes direct",
  "      or contributory patent infringement, then any patent licenses",
  "      granted to You under this License for that Work shall terminate",
  "      as of the date such litigation is filed.",
  "",
  "   4. Redistribution. You may reproduce and distribute copies of the",
  "      Work or Derivative Works thereof in any medium, with or without",
  "      modifications, and in Source or Object form, provided that You",
  "      meet the following conditions:",
  "",
  "      (a) You must give any other recipients of the Work or",
  "          Derivative Works a copy of this License; and",
  "",
  "      (b) You must cause any modified files to carry prominent notices",
  "          stating that You changed the files; and",
  "",
  "      (c) You must retain, in the Source form of any Derivative Works",
  "          that You distribute, all copyright, patent, trademark, and",
  "          attribution notices from the Source form of the Work,",
  "          excluding those notices that do not pertain to any part of",
  "          the Derivative Works; and",
  "",
  "      (d) If the Work includes a \"NOTICE\" text file as part of its",
  "          distribution, then any Derivative Works that You distribute must",
  "          include a readable copy of the attribution notices contained",
  "          within such NOTICE file, excluding those notices that do not",
  "          pertain to any part of the Derivative Works, in at least one",
  "          of the following places: within a NOTICE text file distributed",
  "          as part of the Derivative Works; within the Source form or",
  "          documentation, if provided along with the Derivative Works; or,",
  "          within a display generated by the Derivative Works, if and",
  "          wherever such third-party notices normally appear. The contents",
  "          of the NOTICE file are for informational purposes only and",
  "          do not modify the License. You may add Your own attribution",
  "          notices within Derivative Works that You distribute, alongside",
  "          or as an addendum to the NOTICE text from the Work, provided",
  "          that such additional attribution notices cannot be construed",
  "          as modifying the License.",
  "",
  "      You may add Your own copyright statement to Your modifications and",
  "      may provide additional or different license terms and conditions",
  "      for use, reproduction, or distribution of Your modifications, or",
  "      for any such Derivative Works as a whole, provided Your use,",
  "      reproduction, and distribution of the Work otherwise complies with",
  "      the conditions stated in this License.",
  "",
  "   5. Submission of Contributions. Unless You explicitly state otherwise,",
  "      any Contribution intentionally submitted for inclusion in the Work",
  "      by You to the Licensor shall be under the terms and conditions of",
  "      this License, without any additional terms or conditions.",
  "      Notwithstanding the above, nothing herein shall supersede or modify",
  "      the terms of any separate license agreement you may have executed",
  "      with Licensor regarding such Contributions.",
  "",
  "   6. Trademarks. This License does not grant permission to use the trade",
  "      names, trademarks, service marks, or product names of the Licensor,",
  "      except as required for reasonable and customary use in describing the",
  "      origin of the Work and reproducing the content of the NOTICE file.",
  "",
  "   7. Disclaimer of Warranty. Unless required by applicable law or",
  "      agreed to in writing, Licensor provides the Work (and each",
  "      Contributor provides its Contributions) on an \"AS IS\" BASIS,",
  "      WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or",
  "      implied, including, without limitation, any warranties or conditions",
  "      of TITLE, NON-INFRINGEMENT, MERCHANTABILITY, or FITNESS FOR A",
  "      PARTICULAR PURPOSE. You are solely responsible for determining the",
  "      appropriateness of using or redistributing the Work and assume any",
  "      risks associated with Your exercise of permissions under this License.",
  "",
  "   8. Limitation of Liability. In no event and under no legal theory,",
  "      whether in tort (including negligence), contract, or otherwise,",
  "      unless required by applicable law (such as deliberate and grossly",
  "      negligent acts) or agreed to in writing, shall any Contributor be",
  "      liable to You for damages, including any direct, indirect, special,",
  "      incidental, or consequential damages of any character arising as a",
  "      result of this License or out of the use or inability to use the",
  "      Work (including but not limited to damages for loss of goodwill,",
  "      work stoppage, computer failure or malfunction, or any and all",
  "      other commercial damages or losses), even if such Contributor",
  "      has been advised of the possibility of such damages.",
  "",
  "   9. Accepting Warranty or Additional Liability. While redistributing",
  "      the Work or Derivative Works thereof, You may choose to offer,",
  "      and charge a fee for, acceptance of support, warranty, indemnity,",
  "      or other liability obligations and/or rights consistent with this",
  "      License. However, in accepting such obligations, You may act only",
  "      on Your own behalf and on Your sole responsibility, not on behalf",
  "      of any other Contributor, and only if You agree to indemnify,",
  "      defend, and hold each Contributor harmless for any liability",
  "      incurred by, or claims asserted against, such Contributor by reason",
  "      of your accepting any such warranty or additional liability.",
  "",
  "   END OF TERMS AND CONDITIONS",
  "",
  "   APPENDIX: How to apply the Apache License to your work.",
  "",
  "      To apply the Apache License to your work, attach the following",
  "      boilerplate notice, with the fields enclosed by brackets \"[]\"",
  "      replaced with your own identifying information. (Don't include",
  "      the brackets!)  The text should be enclosed in the appropriate",
  "      comment syntax for the file format. We also recommend that a",
  "      file or class name and description of purpose be included on the",
  "      same \"printed page\" as the copyright notice for easier",
  "      identification within third-party archives.",
  "",
  "   Copyright [yyyy] [name of copyright owner]",
  "",
  "   Licensed under the Apache License, Version 2.0 (the \"License\");",
  "   you may not use this file except in compliance with the License.",
  "   You may obtain a copy of the License at",
  "",
  "       http://www.apache.org/licenses/LICENSE-2.0",
  "",
  "   Unless required by applicable law or agreed to in writing, software",
  "   distributed under the License is distributed on an \"AS IS\" BASIS,",
  "   WITHOUT WARRANTIES OR CONDITIONS OF ANY KIND, either express or implied.",
  "   See the License for the specific language governing permissions and",
  "   limitations under the License.",
].join('\n') + '\n';

const CONTRIBUTING_TEMPLATE = [
  "# 参与贡献 / Contributing",
  "",
  "不管是发现问题、补充文档还是改代码，都欢迎。动手前先读这一页，能省掉来回沟通。",
  "",
  "## 先做两件事",
  "",
  "- 搜一下已有的 issue 和 PR，确认没有人提过同样的事。",
  "- 改动比较大、或者拿不准该不该改，先开一个 issue 说清楚想法，讨论定了再写代码。",
  "",
  "## 怎么提问题（Issue）",
  "",
  "1. 到仓库的 Issues 页新建一个问题（GitHub 上是「New issue」）。",
  "2. 标题一句话说清现象。",
  "3. 正文写明：",
  "   - 你做了什么、期望看到什么、实际看到什么；",
  "   - 用的版本（tag 或 commit）和运行环境（系统、依赖版本）；",
  "   - 能复现的最小步骤或示例；有报错就贴完整的报错文字。",
  "4. 贴日志和配置前先检查：密钥、令牌、账号密码、内网地址要删掉或换成占位符。",
  "",
  "## 怎么提 PR",
  "",
  "1. 从最新的主干切一个分支，一个 PR 只做一件事。",
  "2. 代码、示例和配置里不要写真实的地址、账号、密码、令牌，一律用占位符。",
  "3. 提交前跑一遍项目自己的测试和构建，确认都能过。",
  "4. PR 描述里写清：改了什么、为什么改、怎么验证的；关联的 issue 写在描述里。",
  "5. 等评审：有意见就按意见改，评审通过后由维护者合并。",
  "",
  "## 沟通约定",
  "",
  "对事不对人。讨论技术时保持尊重和耐心，不同意见摆事实、给依据。",
].join('\n') + '\n';

const README_TEMPLATE = [
  "# {{项目名}}",
  "",
  "{{一句话简介}}",
  "",
  "[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)",
  "",
  "## 获取代码",
  "",
  "git clone <仓库地址>（仓库公开后把 `<仓库地址>` 换成实际地址）",
  "",
  "## 参与贡献",
  "",
  "提问题、提 PR 的流程见 [CONTRIBUTING.md](CONTRIBUTING.md)。",
  "",
  "## 发版",
  "",
  "哪些改动要发版、怎么发，见 [RELEASING.md](RELEASING.md)。",
  "",
  "## License",
  "",
  "MIT License，全文见 [LICENSE](LICENSE)。Copyright {{年份}} {{版权人}}",
].join('\n') + '\n';
const README_APACHE_BADGE = "[![License](https://img.shields.io/badge/License-Apache_2.0-blue.svg)](LICENSE)";
const README_APACHE_LICENSE_LINE = "Apache License 2.0，全文见 [LICENSE](LICENSE)。Copyright {{年份}} {{版权人}}";

const RELEASING_TEMPLATE = [
  "# 发版规定 / Release Policy",
  "",
  "> 这是孵化向导生成的草稿，按项目的实际情况改。核心原则：版本号和 tag 代表一次对外发布的内容。",
  "",
  "## 一、哪些改动才发版",
  "",
  "- 会影响使用者的：新功能、行为变化、问题修复、依赖或安装方式变化",
  "- 可以攒着一起发，不用每提交一次就发一版",
  "",
  "## 二、哪些改动不发版",
  "",
  "- 只改文档、注释、测试，不影响使用者",
  "- 纯内部重构，行为不变",
  "",
  "## 三、版本号规则（A.YYMM.C.D）",
  "",
  "| 位 | 什么时候加 | 例子 |",
  "|----|-----------|------|",
  "| A | 有不兼容的改动，使用者升级要改自己的代码 | 删掉或改掉已有的接口 |",
  "| YYMM | 发版的年月：两位年 + 两位月，发版时自动变 | 2026 年 12 月 → 2612；2027 年 1 月 → 2701 |",
  "| C | 当月功能大版本号，从 1 起；每发一个功能版本加 1，跨月归 1 | 2612.3 → 2612.4；2027 年 1 月首次 → 2701.1 |",
  "| D | 小修复号，从 0 起；同一功能版本上每做一次 minor fix 加 1，发新功能时归 0 | 1.2612.3 → 1.2612.3.1 |",
  "",
  "版本号必须是四段纯数字（A.YYMM.C.D；工具和客户端按四段解析，旧三段视同 D=0）。功能发布发大版本号（C+1、D 归 0），minor fix 发小版本号（D+1）。",
  "",
  "## 四、发版前检查",
  "",
  "1. 测试全部通过",
  "2. 构建成功，产物能用",
  "3. 更新记录（CHANGELOG 或 Release 说明）写清改了什么",
  "4. README 的安装方式、功能清单、版本号和实际一致",
  "5. 开源发布前检查齐备：LICENSE、CONTRIBUTING.md、README 顶部的 License 徽章",
  "6. 没有把密钥、令牌、真实地址提交进仓库",
  "",
  "## 五、发版步骤",
  "",
  "1. 确认改动都已合进主干，工作区干净",
  "2. 按第三节定新版本号，更新版本号文件",
  "3. 提交并推送主干",
  "4. 打 tag 并推送：git tag vA.YYMM.C.D && git push origin vA.YYMM.C.D",
  "5. 在仓库的 Releases 页基于这个 tag 写发布说明",
  "",
  "## 六、发版后验证",
  "",
  "- 安装包或构建产物能下载、能安装、能启动",
  "- 版本号显示正确",
  "- 持续集成全部通过",
  "",
  "## 七、发错了怎么恢复",
  "",
  "- 还没被使用者装上：删掉 tag 和 Release，修好后重新打同一个版本号",
  "- 已经有人装上：不要再动这个版本，发一个更高的 PATCH，并在说明里写清原因",
].join('\n') + '\n';

function validName(name) {
  return typeof name === 'string' && NAME_RE.test(name);
}

// 可建：目标不存在，或存在但为空目录（幂等重跑）
function targetReady(target) {
  let st = null;
  try { st = fs.statSync(target); } catch { return true; }
  if (!st.isDirectory()) return false;
  return fs.readdirSync(target).length === 0;
}

function profileYaml(name, title, stacks) {
  return `apiVersion: 1
profile:
  name: ${name}
  type: business
  title: ${title}
  depends: [${stacks.join(', ')}]

knowledge:
  inject: CLAUDE.md
  sections:
${KNOWLEDGE_SECTIONS.map((s) => `    ${s}: knowledge/${s}/index.md`).join('\n')}

workspace:
  root: workspace
  index: workspace/INDEX.md
  stages:
${STAGE_DIRS.map(([k, d]) => `    ${k}: ${d}`).join('\n')}
  conventions:
    enum_pool: workspace/01-solution/04-business-enum.md
    common_enums: workspace/01-solution/03-common-enums.md
    select_pool: workspace/01-solution/05-select-service-pool.md
`;
}

function indexYaml(name) {
  return `---
# ${name} 工作区索引（schema 见 engine/01-pipeline-definition.md §2.5；由孵化向导初始化，
# 流水线阶段状态随 /design、/feature、/validate 推进更新）
pipeline: []
reference:
  - { title: 枚举池, path: workspace/01-solution/04-business-enum.md }
  - { title: 公共枚举, path: workspace/01-solution/03-common-enums.md }
  - { title: 选择服务池, path: workspace/01-solution/05-select-service-pool.md }
modules:
  - name: ${name}
    domain: core
    stages:
      requirement:  { status: todo, note: 待 /design（D0-D4） }
      api:          { status: todo, note: 随设计阶段生成 }
      interaction:  { status: todo, note: 随设计阶段生成 }
      backend:      { status: todo, note: 待 B1-B7（/feature） }
      frontend:     { status: todo, note: 待 F1-F4（/feature） }
      validation:   { status: todo, note: Gate 2 未执行 }
    gates:
      gate1: { status: pending, note: 待设计完成后 /validate }
      gate2: { status: pending, note: 待代码完成后 /validate }
---
`;
}

function claudemd(title) {
  return `# ${title}

业务项目仓（由 engine 工作台孵化向导创建；引擎不驻留本仓，栈资产经激活挂载）。

## Profile 绑定

当前激活：无（纯引擎态）

> 激活：/profile use <name>

## 文档

- profiles/<name>/workspace/ — 设计文档（00-architecture / 01-solution / 02-detailed / 05-reports）
- profiles/<name>/knowledge/ — 知识库四节（/profile kb 蒸馏）
`;
}

// 落盘器：根边界断言（纵深防御：name 白名单之上再拦一道），相对路径记进 files
function makeWriter(rootAbs, files) {
  return (rel, content) => {
    const abs = path.resolve(rootAbs, rel);
    if (!abs.startsWith(rootAbs + path.sep)) {
      const e = new Error(t('srv.scaffold.pathEscapes', { n1: rel })); e.code = 'E-WIZ-1'; throw e;
    }
    fs.mkdirSync(path.dirname(abs), { recursive: true });
    fs.writeFileSync(abs, content);
    files.push(rel.split(path.sep).join('/'));
  };
}

// 落盘序列：仅创建，不激活不注册（激活/注册由 server 编排，02 §2.2）。
// w() 内做根边界断言（纵深防御：name 白名单之上再拦一道）。
function scaffoldProject(target, { name, title, stacks, idea, openSource }) {
  if (!validName(name)) {
    const e = new Error(`项目名非法：${name}（需 ^[a-z][a-z0-9-]{1,31}$）`); e.code = 'E-WIZ-2'; throw e;
  }
  if (!targetReady(target)) {
    const e = new Error(t('srv.scaffold.targetExists', { n1: target })); e.code = 'E-WIZ-1'; throw e;
  }
  const rootAbs = path.resolve(target);
  const displayTitle = (title && title.trim()) || name;
  const files = [];
  const w = makeWriter(rootAbs, files);

  w('.claude/settings.json', JSON.stringify({ env: {} }, null, 2) + '\n');
  // 布局（实施修正 D-W7a）：knowledge/ 与 workspace/ 位于 profiles/<name>/ 下——
  // core C-04/C-05 按 profiles/<name>/<rel> 解析（与既有孵化形态同构），仓根平铺会 FAIL 门禁。
  w(`profiles/${name}/profile.yaml`, profileYaml(name, displayTitle, stacks));
  // knowledge inject 目标（C-04）：profile 级知识注入文件，/profile kb 蒸馏的主战场
  w(`profiles/${name}/CLAUDE.md`, `# ${displayTitle} 知识注入\n\n> 占位骨架——由 /profile kb 蒸馏填充业务概念与决策。\n`);
  for (const sec of KNOWLEDGE_SECTIONS) {
    w(`profiles/${name}/knowledge/${sec}/index.md`, `# ${sec} 知识库\n\n> 占位骨架——由 /profile kb 在项目会话中蒸馏填充。\n\n- 待补充\n`);
  }
  w(`profiles/${name}/workspace/INDEX.md`, indexYaml(name));
  if (idea && idea.trim()) {
    w(`profiles/${name}/workspace/00-architecture/idea.md`, `# 想法（孵化种子）\n\n${idea.trim()}\n`);
  } else {
    w(`profiles/${name}/workspace/00-architecture/.gitkeep`, '');
  }
  for (const [, dir] of STAGE_DIRS.slice(1)) w(`profiles/${name}/${dir}/.gitkeep`, '');
  w(`profiles/${name}/workspace/01-solution/.gitkeep`, '');
  for (const conv of CONVENTIONS) {
    w(`profiles/${name}/workspace/01-solution/${conv}`, '# 占位\n\n（随 D2/D3 阶段填充）\n');
  }
  w('CLAUDE.md', claudemd(displayTitle));
  // 开源架子（D-OS-11）：写完 CLAUDE.md 之后生成；openSource 缺省时不生成任何开源文件
  if (openSource) {
    let tagline = typeof openSource.tagline === 'string' ? openSource.tagline.trim() : '';
    if (!tagline && typeof idea === 'string' && idea.trim()) {
      tagline = idea.trim().split(/\r\n|\r|\n/)[0].trim().slice(0, 120);
    }
    const osResult = scaffoldOpenSource(rootAbs, {
      name,
      title: displayTitle,
      tagline,
      license: openSource.license,
      copyrightHolder: openSource.copyrightHolder,
      year: new Date().getFullYear(),
    });
    files.push(...osResult.files);
  }
  return { target: rootAbs, files };
}

// 模板变量单遍替换（D-OS-11，Gate 1 I-3）：替换进去的值原样保留、不再扫描
function renderOpenSourceTemplate(tpl, vars) {
  return tpl.replace(/\{\{(项目名|一句话简介|年份|版权人)\}\}/g, (m, key) => (vars[key] === undefined ? m : String(vars[key])));
}

// 开源架子（D-OS-11~D-OS-15）：四份文件；已有文件不覆盖（记入 skipped）；不生成 .gitignore
function scaffoldOpenSource(target, opts = {}) {
  const { name, title, tagline, license, copyrightHolder, year } = opts;
  const rootAbs = path.resolve(target);
  const displayTitle = (typeof title === 'string' && title.trim()) || name || '';
  const holder = typeof copyrightHolder === 'string' ? copyrightHolder.trim() : '';
  const summaryRaw = typeof tagline === 'string' ? tagline.trim() : '';
  const summary = summaryRaw || OPEN_SOURCE_TAGLINE_FALLBACK;
  const yearText = String(year === undefined || year === null ? new Date().getFullYear() : year);
  const vars = { 项目名: displayTitle, 一句话简介: summary, 年份: yearText, 版权人: holder };
  const isApache = license === 'Apache-2.0';
  let readmeTpl = README_TEMPLATE;
  if (isApache) {
    readmeTpl = readmeTpl
      .replace('[![License: MIT](https://img.shields.io/badge/License-MIT-yellow.svg)](LICENSE)', README_APACHE_BADGE)
      .replace('MIT License，全文见 [LICENSE](LICENSE)。Copyright {{年份}} {{版权人}}', README_APACHE_LICENSE_LINE);
  }
  const outputs = [
    ['LICENSE', renderOpenSourceTemplate(isApache ? LICENSE_APACHE_TEMPLATE : LICENSE_MIT_TEMPLATE, vars)],
    ['CONTRIBUTING.md', renderOpenSourceTemplate(CONTRIBUTING_TEMPLATE, vars)],
    ['README.md', renderOpenSourceTemplate(readmeTpl, vars)],
    ['RELEASING.md', renderOpenSourceTemplate(RELEASING_TEMPLATE, vars)],
  ];
  const files = [];
  const skipped = [];
  const w = makeWriter(rootAbs, files);
  for (const [rel, rawContent] of outputs) {
    if (fs.existsSync(path.resolve(rootAbs, rel))) {
      skipped.push(rel);
      continue;
    }
    // UTF-8 无 BOM、LF 换行（D-OS-11）：Windows 检出后源码多行字符串可能是 CRLF，先归一再写
    w(rel, rawContent.replace(/\r\n/g, '\n'));
  }
  return { files, skipped };
}

// 向导开源字段校验（D-OS-8）：openSource 不为 true 时返回 null；不合法抛带 code 与 statusCode=400 的错误
function echoValue(v) {
  const s = typeof v === 'string' ? v : (JSON.stringify(v) === undefined ? String(v) : JSON.stringify(v));
  return s.replace(/[\u0000-\u001f\u007f]/g, '').slice(0, 40);
}

function wizError(code, key, params) {
  const e = new Error(t(key, params));
  e.code = code;
  e.statusCode = 400;
  return e;
}

function normalizeOpenSourceRequest(body, gitName) {
  const b = body || {};
  const rawOs = b.openSource;
  if (rawOs === undefined || rawOs === false) return null;
  if (typeof rawOs !== 'boolean') {
    throw wizError('E-WIZ-5', 'srv.wizard.badOpenSource', { n1: echoValue(rawOs) });
  }

  let license = b.license;
  if (license === undefined || license === null || license === '') license = 'MIT';
  else if (license !== 'MIT' && license !== 'Apache-2.0') {
    throw wizError('E-WIZ-6', 'srv.wizard.badLicense', { n1: echoValue(license) });
  }

  const badChars = /[\u0000-\u001f\u007f\u2028\u2029]/;
  const rawHolder = b.copyrightHolder;
  let holder;
  if (rawHolder === undefined || rawHolder === null) holder = '';
  else if (typeof rawHolder !== 'string') throw wizError('E-WIZ-8', 'srv.wizard.badHolder');
  else holder = rawHolder;
  if (badChars.test(holder) || holder.trim().length > 200) throw wizError('E-WIZ-8', 'srv.wizard.badHolder');
  holder = holder.trim();
  if (!holder) {
    const fromGit = typeof gitName === 'string' ? gitName.trim() : '';
    if (!fromGit) throw wizError('E-WIZ-7', 'srv.wizard.noHolder');
    if (badChars.test(fromGit) || fromGit.length > 200) throw wizError('E-WIZ-8', 'srv.wizard.badHolder');
    holder = fromGit;
  }

  const tagline = typeof b.tagline === 'string' ? b.tagline.split(/\r\n|\r|\n/)[0].trim().slice(0, 120) : '';
  return { license, copyrightHolder: holder, tagline };
}

// 版权人默认值（D-OS-9）：读本机 git 全局用户名；git 不可用 / 失败 / 为空 / 超时都返回 null，不抛错
function gitUserName({ cwd, env, timeout } = {}) {
  try {
    const r = spawnSync('git', ['config', '--get', 'user.name'], {
      cwd: cwd || os.homedir(),
      env: env || process.env,
      timeout: typeof timeout === 'number' ? timeout : 3000,
      encoding: 'utf8',
      windowsHide: true,
    });
    if (r.error || r.status !== 0 || typeof r.stdout !== 'string') return null;
    const name = r.stdout.trim();
    return name || null;
  } catch {
    return null;
  }
}

// D-W4：git init 幂等（已存在 .git 或 git 不可用时跳过，不阻塞向导）
function gitInit(target) {
  if (fs.existsSync(path.join(target, '.git'))) return { initialized: false, reason: 'already' };
  const r = spawnSync('git', ['init'], { cwd: target, encoding: 'utf8', windowsHide: true });
  return r.status === 0
    ? { initialized: true }
    : { initialized: false, reason: r.error ? r.error.code : `exit ${r.status}` };
}

module.exports = { validName, targetReady, scaffoldProject, scaffoldOpenSource, normalizeOpenSourceRequest, gitUserName, gitInit, NAME_RE };
