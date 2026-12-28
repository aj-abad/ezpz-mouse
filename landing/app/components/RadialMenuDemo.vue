<template>
  <div>
    <!-- Keyboard: arrows move around the ring, Enter runs or opens, Escape goes back. -->
    <svg
      ref="ring"
      viewBox="-200 -200 400 400"
      role="application"
      tabindex="0"
      aria-label="Radial menu demo. Arrow keys choose an option, Enter runs it, Escape goes back."
      class="mx-auto block w-full max-w-105 touch-none rounded-full outline-lilac select-none"
      :class="held ? 'cursor-none' : 'cursor-grab'"
      @mousedown.prevent
      @pointerdown="press"
      @pointermove="move"
      @pointerup="release"
      @pointercancel="close"
      @keydown="onKey"
      @blur="onBlur"
      @contextmenu.prevent>
      <circle :r="OUTER" class="ring-face stroke-white/45" stroke-width="1.5" />

      <template v-if="selected !== null">
        <path :d="sector(selected)" class="fill-white/18" />
        <path :d="rim(selected)" class="fill-none stroke-lilac" stroke-width="4" />
      </template>

      <line
        v-for="(_, index) in level"
        :key="`divider-${index}`"
        v-bind="divider(index)"
        class="stroke-white/20" />

      <circle
        :r="INNER"
        :class="
          selected === null ? 'fill-white/25 stroke-white/80' : 'fill-black/40 stroke-white/40'
        "
        stroke-width="1.5" />
      <path
        :d="folder ? 'M2 -11 L-3 -6 L2 -1' : 'M-5 -5 L5 5 M5 -5 L-5 5'"
        class="fill-none stroke-white"
        stroke-width="1.6" />
      <text v-if="folder" y="18" text-anchor="middle" class="folder-label fill-white font-medium">
        {{ folder.label }}
      </text>

      <g v-for="(item, index) in level" :key="item.label">
        <text
          v-bind="point(index, LABEL_RADIUS)"
          text-anchor="middle"
          dominant-baseline="central"
          class="option-label font-medium"
          :class="selected === index ? 'fill-white' : 'fill-white/85'">
          {{ item.label }}
        </text>
        <path
          v-if="item.items"
          d="M-4 3 L0 -2 L4 3"
          :transform="chevron(index)"
          class="fill-none stroke-white"
          stroke-width="1.6" />
      </g>

      <path
        v-if="held"
        d="M0 0V17L4.2 13L7.2 19.5L10 18.3L7.1 12H12.5Z"
        :transform="`translate(${ghost.x * GHOST_REACH} ${ghost.y * GHOST_REACH})`"
        class="fill-white stroke-black/60" />
    </svg>

    <p class="mt-5 text-center text-ink-3" aria-live="polite">{{ message }}</p>
  </div>
</template>

<script setup lang="ts">
interface Item {
  label: string;
  items?: Item[];
}

const MENU: Item[] = [
  { label: "Copy" },
  { label: "Paste" },
  { label: "Screenshot" },
  {
    label: "Media",
    items: [{ label: "Play" }, { label: "Next" }, { label: "Mute" }, { label: "Previous" }],
  },
  { label: "Lock" },
  { label: "Undo" },
];

const OUTER = 186;
const INNER = 56;
const LABEL_RADIUS = 126;
const GHOST_REACH = 180;

// Shares of the radius and timings match the agent's RoseTracker and ButtonEngine, so the demo feels like the app.
const CENTER = 0.3;
const CENTER_HYSTERESIS = 0.067;
const ANGLE_HYSTERESIS = Math.PI / 30;
const FOLDER_AT = 0.9375;
const BACK_MS = 350;

const ring = useTemplateRef<SVGSVGElement>("ring");
const held = ref(false);
const folder = ref<Item | null>(null);
const selected = ref<number | null>(null);
const ghost = ref({ x: 0, y: 0 });
const message = ref("Press and hold, push towards an option, let go.");

const level = computed(() => folder.value?.items ?? MENU);
const slice = computed(() => (2 * Math.PI) / level.value.length);

let last = { x: 0, y: 0 };
let leftCenter = false;
let backTimer: ReturnType<typeof setTimeout> | undefined;

function show(next: Item | null) {
  clearTimeout(backTimer);
  backTimer = undefined;
  folder.value = next;
  selected.value = null;
  ghost.value = { x: 0, y: 0 };
  leftCenter = false;
}

function close() {
  held.value = false;
  show(null);
}

function press(event: PointerEvent) {
  if (event.button !== 0 || held.value) return;
  ring.value?.setPointerCapture(event.pointerId);
  show(null);
  held.value = true;
  last = { x: event.clientX, y: event.clientY };
}

function move(event: PointerEvent) {
  if (!held.value || !ring.value) return;
  const radius = (ring.value.getBoundingClientRect().width / 400) * OUTER;
  let x = ghost.value.x + (event.clientX - last.x) / radius;
  let y = ghost.value.y + (event.clientY - last.y) / radius;
  last = { x: event.clientX, y: event.clientY };
  const distance = Math.hypot(x, y);
  if (distance > 1) {
    x /= distance;
    y /= distance;
  }
  ghost.value = { x, y };
  selected.value = pick(x, y);

  const item = selected.value === null ? undefined : level.value[selected.value];
  if (item?.items && distance >= FOLDER_AT) {
    show(item);
  } else if (item) {
    leftCenter = true;
    clearTimeout(backTimer);
    backTimer = undefined;
  } else if (folder.value && leftCenter && backTimer === undefined) {
    backTimer = setTimeout(() => show(null), BACK_MS);
  }
}

/** The option at a point, which holds on to the current one a little past its edges so it doesn't flicker. */
function pick(x: number, y: number): number | null {
  const current = selected.value;
  if (Math.hypot(x, y) < (current === null ? CENTER : CENTER - CENTER_HYSTERESIS)) return null;
  const angle = Math.atan2(x, -y);
  if (current !== null) {
    const offset = angle - current * slice.value;
    const wrapped = Math.atan2(Math.sin(offset), Math.cos(offset));
    if (Math.abs(wrapped) < slice.value / 2 + ANGLE_HYSTERESIS) return current;
  }
  const count = level.value.length;
  return (Math.round(angle / slice.value) + count) % count;
}

function release() {
  if (!held.value) return;
  const item = selected.value === null ? undefined : level.value[selected.value];
  if (item?.items) message.value = `Push all the way out to open ${item.label}.`;
  else if (item) ran(item);
  else message.value = "Let go in the middle, so nothing happened.";
  close();
}

function ran(item: Item) {
  message.value = `${item.label}. Or it would be, if this weren’t a website.`;
}

function onKey(event: KeyboardEvent) {
  if (held.value) return;
  const count = level.value.length;
  const current = selected.value;
  switch (event.key) {
    case "ArrowRight":
    case "ArrowDown":
      selected.value = current === null ? 0 : (current + 1) % count;
      break;
    case "ArrowLeft":
    case "ArrowUp":
      selected.value = current === null ? count - 1 : (current + count - 1) % count;
      break;
    case "Enter":
    case " ": {
      const item = current === null ? undefined : level.value[current];
      if (item?.items) {
        show(item);
        message.value = `${item.label} opened.`;
      } else if (item) {
        ran(item);
        show(null);
      }
      event.preventDefault();
      return;
    }
    case "Escape":
      show(null);
      return;
    default:
      return;
  }
  event.preventDefault();
  const item = selected.value === null ? undefined : level.value[selected.value];
  if (item) message.value = item.items ? `${item.label}, folder` : item.label;
}

function onBlur() {
  if (!held.value) show(null);
}

function polar(angle: number, radius: number) {
  // Rounded so the server and browser render the same digits.
  return {
    x: Number((Math.sin(angle) * radius).toFixed(2)),
    y: Number((-Math.cos(angle) * radius).toFixed(2)),
  };
}

const point = (index: number, radius: number) => polar(index * slice.value, radius);

function divider(index: number) {
  const angle = (index - 0.5) * slice.value;
  const from = polar(angle, INNER + 3);
  const to = polar(angle, OUTER - 2);
  return { x1: from.x, y1: from.y, x2: to.x, y2: to.y };
}

function sector(index: number) {
  const start = (index - 0.5) * slice.value;
  const end = (index + 0.5) * slice.value;
  const [a, b, c, d] = [
    polar(start, OUTER),
    polar(end, OUTER),
    polar(end, INNER),
    polar(start, INNER),
  ];
  return `M${a.x} ${a.y} A${OUTER} ${OUTER} 0 0 1 ${b.x} ${b.y} L${c.x} ${c.y} A${INNER} ${INNER} 0 0 0 ${d.x} ${d.y}Z`;
}

function rim(index: number) {
  const radius = OUTER - 2.5;
  const from = polar((index - 0.5) * slice.value + 0.026, radius);
  const to = polar((index + 0.5) * slice.value - 0.026, radius);
  return `M${from.x} ${from.y} A${radius} ${radius} 0 0 1 ${to.x} ${to.y}`;
}

function chevron(index: number) {
  const { x, y } = point(index, OUTER - 13);
  return `translate(${x} ${y}) rotate(${(index * 360) / level.value.length})`;
}

onBeforeUnmount(() => clearTimeout(backTimer));
</script>

<style lang="postcss" scoped>
.ring-face {
  fill: #16171c;
}
.folder-label {
  font-size: 11px;
}
.option-label {
  font-size: 15px;
}
</style>
