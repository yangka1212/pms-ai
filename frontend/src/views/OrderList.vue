<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { getOrders, type OrderDto } from '../api/client'

const orders = ref<OrderDto[]>([])

const badge: Record<string, string> = {
  已确认: '#4f8cff', 已入住: '#21bf73', 已退房: '#888', 已取消: '#e0563b'
}

async function load() {
  orders.value = await getOrders()
}
onMounted(load)
defineExpose({ load })
</script>

<template>
  <div class="panel">
    <div class="head">
      <h3>订单列表</h3>
      <button @click="load">刷新</button>
    </div>
    <table>
      <thead>
        <tr><th>订单号</th><th>客人</th><th>房间</th><th>状态</th><th>入住</th><th>退房</th><th>金额</th></tr>
      </thead>
      <tbody>
        <tr v-for="o in orders" :key="o.orderNo">
          <td>{{ o.orderNo }}</td>
          <td>{{ o.guestName }}</td>
          <td>{{ o.roomNo }}</td>
          <td><span class="tag" :style="{ background: badge[o.status] }">{{ o.status }}</span></td>
          <td>{{ o.checkIn }}</td>
          <td>{{ o.checkOut }}</td>
          <td>¥{{ o.amount }}</td>
        </tr>
      </tbody>
    </table>
  </div>
</template>

<style scoped>
.panel { padding: 16px; }
.head { display: flex; justify-content: space-between; align-items: center; }
.head button { padding: 4px 12px; border: 1px solid #d0d7de; background: #fff; border-radius: 6px; cursor: pointer; }
table { width: 100%; border-collapse: collapse; margin-top: 12px; font-size: 13px; }
th, td { text-align: left; padding: 8px 10px; border-bottom: 1px solid #eee; }
th { color: #888; font-weight: 500; }
.tag { color: #fff; padding: 2px 8px; border-radius: 10px; font-size: 12px; }
</style>
