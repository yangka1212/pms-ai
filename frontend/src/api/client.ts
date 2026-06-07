export interface RoomDto {
  roomNo: string
  roomType: string
  floor: number
  status: string
  remark?: string
}

export interface OrderDto {
  orderNo: string
  guestName: string
  roomNo: string
  status: string
  checkIn: string
  checkOut: string
  amount: number
}

export const getRooms = () => fetch('/api/rooms').then(r => r.json() as Promise<RoomDto[]>)
export const getOrders = () => fetch('/api/orders').then(r => r.json() as Promise<OrderDto[]>)

export type StreamEvent =
  | { type: 'text'; payload: { text: string } }
  | { type: 'tool'; payload: { name: string; status: string; args?: unknown } }
  | { type: 'done'; payload: Record<string, never> }
  | { type: 'error'; payload: { message: string } }

// /api/chat-manual 的 trace 单条：要么是一次工具调用，要么是最终回答
export interface ChatTraceEntry {
  round: number
  action: 'tool' | 'final'
  name?: string
  args?: unknown
  result?: unknown
  text?: string
}

export interface ManualChatResponse {
  answer: string
  rounds: number
  trace: ChatTraceEntry[]
}

/**
 * 调用非流式手写循环对话接口 /api/chat-manual。
 * 一次性返回最终答案 + 每轮工具调用的 trace。
 */
export async function sendChat(
  sessionId: string,
  message: string
): Promise<ManualChatResponse> {
  const res = await fetch('/api/chat-manual', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ sessionId, message })
  })
  if (!res.ok) throw new Error(`HTTP ${res.status}`)
  return res.json() as Promise<ManualChatResponse>
}

/**
 * 调用流式对话接口。EventSource 只支持 GET，这里用 fetch + ReadableStream 读 SSE。
 */
export async function streamChat(
  sessionId: string,
  message: string,
  onEvent: (e: StreamEvent) => void,
  signal?: AbortSignal
) {
  const res = await fetch('/api/chat', {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify({ sessionId, message }),
    signal
  })
  if (!res.body) throw new Error('无响应流')

  const reader = res.body.getReader()
  const decoder = new TextDecoder()
  let buffer = ''

  while (true) {
    const { done, value } = await reader.read()
    if (done) break
    buffer += decoder.decode(value, { stream: true })

    // SSE 以 \n\n 分隔事件
    let idx
    while ((idx = buffer.indexOf('\n\n')) !== -1) {
      const chunk = buffer.slice(0, idx).trim()
      buffer = buffer.slice(idx + 2)
      if (chunk.startsWith('data:')) {
        const json = chunk.slice(5).trim()
        try {
          onEvent(JSON.parse(json) as StreamEvent)
        } catch {
          /* 忽略半包 */
        }
      }
    }
  }
}
