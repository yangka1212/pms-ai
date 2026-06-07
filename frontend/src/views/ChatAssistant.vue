<script setup lang="ts">
import { ref, nextTick, watch } from 'vue'
import MarkdownIt from 'markdown-it'
import { useChatStore } from '../stores/chat'

const chat = useChatStore()
const input = ref('')
const listEl = ref<HTMLElement | null>(null)

// html:false 不解析内联 HTML，避免 XSS；linkify 自动识别链接；breaks 单换行也换行
const md = new MarkdownIt({ html: false, linkify: true, breaks: true })
const render = (text: string) => md.render(text)

const examples = [
  '查一下张伟的订单',
  '8203房间清扫完了，设为可售',
  '把8205设成维修中，原因是水管漏水',
  '今天有哪些已入住的订单？'
]

async function submit() {
  const text = input.value
  input.value = ''
  await chat.send(text)
}

watch(() => chat.messages.map(m => m.content + m.tools.join()).join(), async () => {
  await nextTick()
  listEl.value?.scrollTo({ top: listEl.value.scrollHeight })
})
</script>

<template>
  <div class="chat">
    <div class="msgs" ref="listEl">
      <div v-if="chat.messages.length === 0" class="empty">
        <p>👋 我是 PMS AI 助手，可以帮你查订单、改房态。试试：</p>
        <button v-for="e in examples" :key="e" class="chip" @click="chat.send(e)">{{ e }}</button>
      </div>
      <div v-for="(m, i) in chat.messages" :key="i" :class="['msg', m.role]">
        <div class="avatar">{{ m.role === 'user' ? '我' : 'AI' }}</div>
        <div class="bubble">
          <!-- 同一种工具可能被调用多次（如批量改多间房），去重后只显示一条提示 -->
          <div v-for="(t, j) in [...new Set(m.tools)]" :key="j" class="tool">🔧 {{ t }}…</div>
          <!-- AI 回复按 markdown 渲染（表格/列表/加粗），用户消息保持纯文本 -->
          <template v-if="m.role === 'assistant'">
            <!-- 还没有正文且加载中：显示「思考中」+ 跳动的三点加载动画 -->
            <div v-if="!m.content && chat.loading" class="thinking">
              思考中<span class="dots"><span></span><span></span><span></span></span>
            </div>
            <div v-else class="md" v-html="render(m.content)"></div>
          </template>
          <div v-else class="plain">{{ m.content }}</div>
        </div>
      </div>
    </div>
    <form class="composer" @submit.prevent="submit">
      <input v-model="input" :disabled="chat.loading" placeholder="输入指令，如：把8203设为可售" />
      <!-- 加载中显示「取消」按钮，点击掐断本次请求；空闲时显示「发送」 -->
      <button v-if="chat.loading" type="button" class="cancel" @click="chat.cancel()">取消</button>
      <button v-else type="submit" :disabled="!input.trim()">发送</button>
    </form>
  </div>
</template>

<style scoped>
.chat { display: flex; flex-direction: column; height: 100%; }
.msgs { flex: 1; overflow-y: auto; padding: 16px; }
.empty { color: #888; }
.chip { display: block; margin: 8px 0; padding: 8px 12px; border: 1px solid #d0d7de;
  background: #fff; border-radius: 8px; cursor: pointer; text-align: left; }
.chip:hover { background: #f0f6ff; border-color: #4f8cff; }
.msg { display: flex; gap: 10px; margin-bottom: 16px; }
.msg.user { flex-direction: row-reverse; }
.avatar { width: 32px; height: 32px; border-radius: 50%; flex-shrink: 0;
  display: grid; place-items: center; font-size: 12px; color: #fff; background: #4f8cff; }
.msg.user .avatar { background: #21bf73; }
.bubble { max-width: 88%; padding: 10px 14px; border-radius: 10px; background: #f3f5f9;
  line-height: 1.6; overflow-x: auto; }
.msg.user .bubble { background: #e6f7ee; }
.plain { white-space: pre-wrap; }
.tool { font-size: 12px; color: #b06400; margin-bottom: 4px; }

/* ---- 思考中加载动画 ---- */
.thinking { color: #888; display: inline-flex; align-items: center; }
.dots { display: inline-flex; margin-left: 2px; }
.dots span { width: 4px; height: 4px; margin: 0 1px; border-radius: 50%;
  background: #888; display: inline-block; animation: blink 1.4s infinite both; }
.dots span:nth-child(2) { animation-delay: .2s; }
.dots span:nth-child(3) { animation-delay: .4s; }
@keyframes blink { 0%, 80%, 100% { opacity: .2; } 40% { opacity: 1; } }
.composer { display: flex; gap: 8px; padding: 12px; border-top: 1px solid #e5e7eb; }
.composer input { flex: 1; padding: 10px 12px; border: 1px solid #d0d7de; border-radius: 8px; }
.composer button { padding: 0 18px; border: none; border-radius: 8px;
  background: #4f8cff; color: #fff; cursor: pointer; }
.composer button:disabled { opacity: .5; cursor: not-allowed; }
.composer button.cancel { background: #e5484d; }

/* ---- markdown 内容样式 ---- */
.md :deep(p) { margin: 6px 0; }
.md :deep(p:first-child) { margin-top: 0; }
.md :deep(p:last-child) { margin-bottom: 0; }
.md :deep(ul), .md :deep(ol) { margin: 6px 0; padding-left: 20px; }
.md :deep(li) { margin: 2px 0; }
.md :deep(table) { border-collapse: collapse; margin: 8px 0; font-size: 13px; width: 100%; }
.md :deep(th), .md :deep(td) { border: 1px solid #dce0e8; padding: 6px 10px; text-align: left; white-space: nowrap; }
.md :deep(th) { background: #eef2f8; font-weight: 600; }
.md :deep(tr:nth-child(even) td) { background: #fafbfd; }
.md :deep(code) { background: #eceef1; padding: 1px 5px; border-radius: 4px; font-size: 12px; }
.md :deep(pre) { background: #2d2d2d; color: #f0f0f0; padding: 10px; border-radius: 8px; overflow-x: auto; }
.md :deep(pre code) { background: none; padding: 0; color: inherit; }
.md :deep(h1), .md :deep(h2), .md :deep(h3) { margin: 10px 0 6px; font-size: 15px; }
.md :deep(hr) { border: none; border-top: 1px solid #e5e7eb; margin: 10px 0; }
.md :deep(a) { color: #4f8cff; }
.md :deep(blockquote) { margin: 6px 0; padding-left: 10px; border-left: 3px solid #d0d7de; color: #666; }
</style>
