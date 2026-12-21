// ai-project-engine 技能 provider（官方 @deepseek-ai/dsh-skill-badge 同构，纯 JS 无构建）。
import { readFile } from 'node:fs/promises'
import { fileURLToPath } from 'node:url'
import { BUNDLED_SKILL_RANK } from '@deepseek-ai/dsh-skill'

const PROVIDER_NAME = 'ai-project-engine'
const SKILL_URL = new URL('../skills/ai-project-engine/SKILL.md', import.meta.url)
const RESOURCE_BASE = {
  kind: 'directory',
  path: fileURLToPath(new URL('../skills/ai-project-engine/', import.meta.url)),
}
const DESCRIPTION = "AI 工程化流水线引擎：需求→设计(D0-D4)→代码生成→双门控交付；profile 管理 /design /pipeline /feature /validate /review /fix /stack 全流程"
const CANDIDATE = {
  name: 'ai-project-engine',
  description: DESCRIPTION,
  invocation: { modelInvocable: true, userInvocable: true },
  provider: PROVIDER_NAME,
  source: 'bundled',
  resourceBase: RESOURCE_BASE,
  rank: BUNDLED_SKILL_RANK,
  locator: SKILL_URL,
}
const provider = {
  name: PROVIDER_NAME,
  list: () => Promise.resolve([CANDIDATE]),
  async get(_candidate) {
    return {
      name: CANDIDATE.name,
      description: CANDIDATE.description,
      invocation: CANDIDATE.invocation,
      provider: CANDIDATE.provider,
      source: CANDIDATE.source,
      resourceBase: RESOURCE_BASE,
      content: await readFile(SKILL_URL, 'utf8'),
    }
  },
}
export const name = 'ai-project-engine'
export const inject = ['skills']
export function apply(ctx) {
  ctx.skills.registerProvider(() => provider)
}
