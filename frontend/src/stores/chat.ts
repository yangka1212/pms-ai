import { defineStore } from 'pinia'
import { ref } from 'vue'
import { streamChat } from '../api/client'

export interface ChatMessage {
  role: 'user' | 'assistant'
  content: string
  tools: string[] // 本轮触发的工具调用提示
}

export const useChatStore = defineStore('chat', () => {
  const sessionId = `web-${Math.floor(Math.random() * 1e9)}`
  const messages = ref<ChatMessage[]>([])
  const loading = ref(false)
  // AI 每执行一次"写"操作（如修改房态）就 +1，右侧看板监听它自动刷新
  const dataVersion = ref(0)
  // 当前请求的中止控制器，用于「取消」：点击发送后再点取消即可掐断这次流
  let controller: AbortController | null = null

  async function send(text: string) {
    if (!text.trim() || loading.value) return
    messages.value.push({ role: 'user', content: text, tools: [] })
    messages.value.push({ role: 'assistant', content: '', tools: [] })
    // 关键：必须取回数组里那份「响应式代理」来改，直接改 push 前的原始对象不会触发视图更新（流式会卡成整段蹦出）
    const assistant = messages.value[messages.value.length - 1]
    loading.value = true
    controller = new AbortController()
    let mutated = false

    try {
      await streamChat(sessionId, text, (e) => {
        if (e.type === 'text') assistant.content += e.payload.text
        else if (e.type === 'tool' && e.payload.status === 'calling') {
          const isWrite = e.payload.name === 'UpdateRoomStatus'
          if (isWrite) mutated = true // 仅写操作才需要刷新看板
          assistant.tools.push(isWrite ? '修改房态' : '查询订单')
        } else if (e.type === 'error') {
          assistant.content += `\n⚠️ 出错：${e.payload.message}`
        }
      }, controller.signal)
    } catch (err) {
      // 用户主动取消（AbortError）只做温和提示，不当成网络错误
      if ((err as Error).name === 'AbortError') {
        assistant.content += assistant.content ? '\n\n⏹️ 已取消' : '⏹️ 已取消'
      } else {
        assistant.content += `\n⚠️ 网络错误：${(err as Error).message}`
      }
    } finally {
      loading.value = false
      controller = null
      // 流结束时工具已执行完、数据已落库，此时再通知刷新最稳妥
      if (mutated) dataVersion.value++
    }
  }

  // 取消正在进行的对话请求；非加载中调用无副作用
  function cancel() {
    controller?.abort()
  }

  return { messages, loading, dataVersion, send, cancel }
})
