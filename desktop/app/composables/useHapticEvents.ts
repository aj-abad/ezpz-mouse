import type { HapticEvent, HapticFolder } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { rememberUndo } from "~/composables/useUndo";
import { eventCommand, sameEventId } from "~/utils/haptics";
import { IconCopy, IconFolder, IconPencilSimple, IconTrash } from "~/utils/icons";
import type { MenuEntry } from "~/utils/menu";
import { copyText } from "~/utils/menu";

const openId = ref<string | null>(null);
// The open event's next ID while it's being renamed: the agent's new state can come before its reply.
const renamingTo = ref<string | null>(null);
/** The event whose ID is being edited, so opening another one ends it. */
const renamingId = ref<string | null>(null);

const byName = (a: string, b: string) => a.localeCompare(b, undefined, { numeric: true });

/** The events other apps send, the folders they're listed in, and changes to them that Ctrl+Z puts back. */
export function useHapticEvents() {
  const { state, attempt } = useAgent();

  const events = computed(() =>
    [...(state.value?.hapticEvents ?? [])].sort((a, b) => byName(a.id, b.id)),
  );
  const folders = computed(() =>
    [...(state.value?.hapticFolders ?? [])].sort((a, b) => byName(a.name, b.name)),
  );
  const find = (id: string | null) =>
    id ? events.value.find((e) => sameEventId(e.id, id)) : undefined;
  const current = computed(() => find(openId.value) ?? find(renamingTo.value) ?? events.value[0]);

  /** The waveforms this mouse has. */
  const supported = computed(() => state.value?.device?.haptics.waveforms ?? []);
  const hapticsOn = computed(() => !!state.value?.device?.haptics.enabled);
  const play = (waveform: string) =>
    attempt("playHaptic", { waveform }, "Couldn't play the haptic");

  /** Opens an event with its ID ready to edit. */
  function startRename(id: string) {
    openId.value = id;
    renamingId.value = id;
  }

  async function save(event: HapticEvent, previous?: string) {
    const follows = !!previous && current.value?.id === previous;
    if (follows) renamingTo.value = event.id;
    const done = await attempt(
      "setHapticEvent",
      { event, previous },
      `Couldn't save “${previous ?? event.id}”`,
    );
    if (follows) {
      if (done && (!openId.value || sameEventId(openId.value, previous))) openId.value = event.id;
      renamingTo.value = null;
    }
    return done;
  }
  const remove = (id: string) => attempt("deleteHapticEvent", { id }, `Couldn't delete “${id}”`);

  /** Saves a change to an event, its ID included. */
  async function change(before: HapticEvent, more: Partial<HapticEvent>) {
    const after = { ...before, ...more };
    if (!(await save(after, before.id))) return false;
    rememberUndo(
      () => save(before, after.id),
      () => save(after, before.id),
      "Edit haptic event",
    );
    return true;
  }

  /** Adds an event with an ID that's free, and opens it for naming. */
  async function create(folder: string | null = null) {
    const waveform = supported.value.includes("Completed")
      ? "Completed"
      : (supported.value[0] ?? "Completed");
    let id = "new-event";
    for (let n = 2; find(id); n++) id = `new-event-${n}`;
    const event: HapticEvent = { id, waveform, folder };
    if (!(await save(event))) return;
    startRename(id);
    rememberUndo(
      () => remove(id),
      () => save(event),
      "Add haptic event",
    );
  }

  async function discard(event: HapticEvent) {
    if (!(await remove(event.id))) return false;
    rememberUndo(
      () => save(event),
      () => remove(event.id),
      "Delete haptic event",
    );
    return true;
  }

  const saveFolder = (folder: HapticFolder) =>
    attempt("setHapticFolder", { folder }, `Couldn't save “${folder.name}”`);
  const removeFolder = (folder: HapticFolder) =>
    attempt("deleteHapticFolder", { id: folder.id }, `Couldn't delete “${folder.name}”`);

  /** Adds a folder and returns its ID, or null if the agent refused it. */
  async function createFolder() {
    const folder = { id: Math.random().toString(36).slice(2, 10), name: "New folder" };
    if (!(await saveFolder(folder))) return null;
    rememberUndo(
      () => removeFolder(folder),
      () => saveFolder(folder),
      "Add folder",
    );
    return folder.id;
  }

  async function renameFolder(before: HapticFolder, name: string) {
    const after = { ...before, name };
    if (!(await saveFolder(after))) return;
    rememberUndo(
      () => saveFolder(before),
      () => saveFolder(after),
      "Rename folder",
    );
  }

  /** Deletes a folder and leaves its events in none. */
  async function discardFolder(folder: HapticFolder) {
    const inside = events.value.filter((e) => e.folder === folder.id);
    if (!(await removeFolder(folder))) return;
    rememberUndo(
      async () => {
        if (!(await saveFolder(folder))) return false;
        for (const event of inside) if (!(await save(event, event.id))) return false;
        return true;
      },
      () => removeFolder(folder),
      "Delete folder",
    );
  }

  const menuFor = (event: HapticEvent): MenuEntry[] => [
    { label: "Rename", icon: IconPencilSimple, select: () => startRename(event.id) },
    {
      label: "Copy command",
      icon: IconCopy,
      select: () => copyText(eventCommand(state.value!.command, event.id), "command"),
    },
    ...(folders.value.length
      ? [
          "separator" as const,
          ...folders.value.map((folder) => ({
            label: `Move to ${folder.name}`,
            icon: IconFolder,
            checked: event.folder === folder.id,
            disabled: event.folder === folder.id,
            select: () => void change(event, { folder: folder.id }),
          })),
          {
            label: "Remove from folder",
            disabled: !event.folder,
            select: () => void change(event, { folder: null }),
          },
        ]
      : []),
    "separator",
    { label: "Delete event", icon: IconTrash, danger: true, select: () => void discard(event) },
  ];

  return {
    events,
    folders,
    current,
    openId,
    renamingId,
    supported,
    hapticsOn,
    play,
    startRename,
    menuFor,
    change,
    create,
    createFolder,
    renameFolder,
    discardFolder,
  };
}
