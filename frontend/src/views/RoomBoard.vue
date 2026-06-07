<script setup lang="ts">
import { ref, onMounted } from 'vue'
import { getRooms, type RoomDto } from '../api/client'

const rooms = ref<RoomDto[]>([])

const colors: Record<string, string> = {
  可售: '#21bf73', 已占用: '#4f8cff', 维修中: '#e0563b', 清扫中: '#f0a500', 锁房: '#888'
}

async function load() {
  rooms.value = await getRooms()
}
onMounted(load)
defineExpose({ load })
</script>

<template>
  <div class="panel">
    <div class="head">
      <h3>房态看板</h3>
      <button @click="load">刷新</button>
    </div>
    <div class="grid">
      <div v-for="r in rooms" :key="r.roomNo" class="cell"
        :style="{ borderTopColor: colors[r.status] }">
        <div class="no">{{ r.roomNo }}</div>
        <div class="type">{{ r.roomType }}</div>
        <div class="status" :style="{ color: colors[r.status] }">{{ r.status }}</div>
        <div class="remark" v-if="r.remark">{{ r.remark }}</div>
      </div>
    </div>
  </div>
</template>

<style scoped>
.panel { padding: 16px; }
.head { display: flex; justify-content: space-between; align-items: center; }
.head button { padding: 4px 12px; border: 1px solid #d0d7de; background: #fff;
  border-radius: 6px; cursor: pointer; }
.grid { display: grid; grid-template-columns: repeat(auto-fill, minmax(110px, 1fr)); gap: 10px; margin-top: 12px; }
.cell { border: 1px solid #e5e7eb; border-top: 3px solid; border-radius: 8px; padding: 10px; background: #fff; }
.no { font-size: 18px; font-weight: 600; }
.type { font-size: 12px; color: #888; }
.status { font-size: 13px; font-weight: 600; margin-top: 4px; }
.remark { font-size: 11px; color: #e0563b; margin-top: 2px; }
</style>
