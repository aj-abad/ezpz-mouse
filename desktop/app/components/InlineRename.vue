<template>
  <form class="flex min-w-0 flex-1 items-center gap-1.5" @submit.prevent="save">
    <input
      ref="input"
      v-model="name"
      :aria-label="label"
      :maxlength="maxlength"
      :aria-invalid="!!problem || undefined"
      class="h-8 min-w-0 flex-1 rounded-lg bg-field px-2.5 text-sm ring-1 ring-inset outline-none!"
      :class="problem ? 'ring-danger' : 'ring-ink'"
      @keydown.escape.stop.prevent="cancel"
      @blur="problem ? cancel() : save()" />
  </form>
</template>

<script setup lang="ts">
const { value, check } = defineProps<{
  value: string;
  label: string;
  maxlength?: number;
  /** Why a name can't be used, or null. Enter then keeps the field open, and leaving it cancels. */
  check?: (name: string) => string | null;
}>();
/** `save` comes with the trimmed name, and only when it changed; anything else cancels. */
const emit = defineEmits<{ save: [name: string]; cancel: []; problem: [text: string | null] }>();

const name = ref(value);
const input = useTemplateRef("input");
onMounted(() => input.value?.select());

const problem = computed(() => check?.(name.value.trim()) ?? null);
watch(problem, (now) => emit("problem", now));

let done = false;
function cancel() {
  if (done) return;
  done = true;
  emit("cancel");
}
function save() {
  if (done || problem.value) return;
  done = true;
  const next = name.value.trim();
  if (next && next !== value) emit("save", next);
  else emit("cancel");
}
</script>
