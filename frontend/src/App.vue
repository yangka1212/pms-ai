<script setup lang="ts">
import { ref, watch } from 'vue'
import ChatAssistant from './views/ChatAssistant.vue'
import RoomBoard from './views/RoomBoard.vue'
import OrderList from './views/OrderList.vue'
import { useChatStore } from './stores/chat'

const tab = ref<'rooms' | 'orders'>('rooms')
const board = ref<InstanceType<typeof RoomBoard> | null>(null)
const list = ref<InstanceType<typeof OrderList> | null>(null)

function refresh() {
  board.value?.load()
  list.value?.load()
}

// AI 执行写操作后 dataVersion 变化，自动刷新看板（手动「↻ 刷新」按钮仍保留作兜底）
const chat = useChatStore()
watch(() => chat.dataVersion, refresh)
</script>

<template>
  <div class="layout">
    <aside class="left">
      <header>🏨 PMS AI 助手</header>
      <ChatAssistant />
    </aside>
    <main class="right">
      <nav>
        <button :class="{ on: tab === 'rooms' }" @click="tab = 'rooms'">房态看板</button>
        <button :class="{ on: tab === 'orders' }" @click="tab = 'orders'">订单列表</button>
        <button class="refresh" @click="refresh">↻ 刷新数据</button>
      </nav>
      <section>
        <RoomBoard v-show="tab === 'rooms'" ref="board" />
        <OrderList v-show="tab === 'orders'" ref="list" />
      </section>
    </main>
  </div>
</template>

<style>
* { box-sizing: border-box; }
body { margin: 0; font-family: system-ui, -apple-system, 'Segoe UI', sans-serif; color: #1f2328; }
.layout { display: flex; height: 100vh; }
.left { width: 560px; display: flex; flex-direction: column; border-right: 1px solid #e5e7eb; }
.left header { padding: 14px 16px; font-weight: 600; font-size: 16px; border-bottom: 1px solid #e5e7eb; }
.right { flex: 1; display: flex; flex-direction: column; overflow: hidden; }
.right nav { display: flex; gap: 8px; padding: 12px 16px; border-bottom: 1px solid #e5e7eb; }
.right nav button { padding: 6px 14px; border: 1px solid #d0d7de; background: #fff; border-radius: 8px; cursor: pointer; }
.right nav button.on { background: #4f8cff; color: #fff; border-color: #4f8cff; }
.right nav .refresh { margin-left: auto; }
.right section { flex: 1; overflow-y: auto; }
</style>
