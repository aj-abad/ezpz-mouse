import type { ButtonAction, ShortcutInfo } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { presetAvailable, PRESETS } from "~/utils/actions";
import { keyLabel } from "~/utils/keys";
import { isGameProfile } from "~/utils/profiles";

/**
 * What an action can be picked from, in the column's list or a menu. An action is a preset such as "Copy", a profile
 * as "profile:<id>", a macOS Shortcut as "appleShortcut:<id>", something to open as "open:app", "open:url" or
 * "open:path", or one of the custom choices: "shortcut" (an inline combination), "hold" (a keyboard key), and "none".
 */
export interface ActionChoiceProps {
  /** The ID of the choice shown. */
  modelValue: string;
  /** The name of the app or Shortcut chosen, for a choice that can't be listed right now. */
  currentName?: string;
  label: string;
  allowHold?: boolean;
  /** Offers "default", what the button does without ezPz, under this name. */
  defaultLabel?: string;
  /** Offers "inherit", whatever the base profile does with the button, under this name. */
  inheritLabel?: string;
  /** Offers switching to each profile. */
  profiles?: boolean;
  /** Choices that aren't actions, such as a gesture preset, listed after the button's own. */
  extras?: GroupedChoice[];
}

/** Choices whose keys are recorded next. */
export const needsKeys = (id: string) => id === "shortcut" || id === "hold";

/** Stands in for an empty list of macOS Shortcuts, and can't be picked. */
export const NO_SHORTCUTS = "noShortcuts";

export interface Choice {
  id: string;
  label: string;
  /** What it's called away from its group's heading, where the label alone wouldn't say what it does. */
  fullLabel?: string;
  hint?: string;
  keywords?: string;
}

export interface GroupedChoice extends Choice {
  group: string;
}

const IS_MAC = navigator.userAgent.includes("Mac");
const SHORT_KEYS: Record<string, string> = {
  ControlLeft: "Ctrl",
  ShiftLeft: "Shift",
  AltLeft: IS_MAC ? "⌥" : "Alt",
  MetaLeft: IS_MAC ? "⌘" : "Win",
};

/** The keys a preset presses, shortened, so people learn what it does without it taking over the row. */
function hintFor(action: ButtonAction) {
  if (action.type !== "press" || !action.keys) return undefined;
  if (action.keys.length === 1 && !action.keys[0]!.startsWith("Key")) return undefined;
  return action.keys.map((key) => SHORT_KEYS[key] ?? keyLabel(key)).join(" ");
}

const OPEN_GROUP = "Open";

const KEYBOARD: Choice[] = [
  {
    id: "shortcut",
    label: "Keyboard shortcut…",
    hint: "On press",
    keywords: "custom keys press record combination chord once",
  },
  {
    id: "hold",
    label: "Keyboard key…",
    hint: "While held",
    keywords: "custom act as modifier hold held keys down repeat",
  },
];

/** How well a choice's name matches what's typed, lowest first; the rest match by group, keys or keywords. */
function rank(choice: Choice, typed: string) {
  const name = (choice.fullLabel ?? choice.label).toLowerCase();
  if (name.startsWith(typed)) return 0;
  if (name.includes(` ${typed}`)) return 1;
  return name.includes(typed) ? 2 : 3;
}

/** The choices, grouped and narrowed by `query`, with the best matches and their groups first. */
export function useActionChoices(options: () => ActionChoiceProps) {
  const { state, call } = useAgent();
  const shortcuts = ref<ShortcutInfo[] | null>(null);

  /** Reads the Shortcuts app again, so one made a moment ago is there. */
  async function refreshShortcuts() {
    if (!state.value?.runsShortcuts) return;
    try {
      shortcuts.value = await call<ShortcutInfo[]>("listShortcuts");
    } catch {
      shortcuts.value ??= [];
    }
  }

  const choices = computed(() => {
    const { modelValue, currentName, allowHold, defaultLabel, inheritLabel, profiles, extras } =
      options();
    const all: GroupedChoice[] = defaultLabel
      ? [
          {
            id: "default",
            group: "This button",
            label: defaultLabel,
            hint: "Default",
            keywords: "reset own",
          },
        ]
      : [];
    if (inheritLabel)
      all.push({
        id: "inherit",
        group: "This button",
        label: inheritLabel,
        keywords: "inherit base default profile same follow",
      });
    all.push(...(extras ?? []));
    for (const choice of KEYBOARD)
      if (allowHold || choice.id !== "hold") all.push({ ...choice, group: "Keys and shortcuts" });
    all.push(
      ...PRESETS.filter(presetAvailable).map((preset) => ({
        id: preset.id,
        group: preset.group,
        label: preset.label,
        hint: hintFor(preset.action),
        keywords: preset.keywords,
      })),
    );
    if (state.value?.opensApps) {
      all.push(
        {
          id: "open:app",
          group: OPEN_GROUP,
          label: "App…",
          fullLabel: "Open app",
          keywords: "launch program application start run",
        },
        {
          id: "open:url",
          group: OPEN_GROUP,
          label: "Website…",
          fullLabel: "Open website",
          keywords: "url link web browser address page",
        },
        {
          id: "open:path",
          group: OPEN_GROUP,
          label: "File or folder…",
          fullLabel: "Open file or folder",
          keywords: "document directory path explorer finder",
        },
      );
    }
    if (state.value?.runsShortcuts) {
      for (const shortcut of shortcuts.value ?? [])
        all.push({
          id: `appleShortcut:${shortcut.id}`,
          group: "Shortcuts",
          label: shortcut.name,
          fullLabel: `Run “${shortcut.name}”`,
          keywords: "shortcuts app automation run",
        });
      if (modelValue.startsWith("appleShortcut:") && !all.some((c) => c.id === modelValue))
        all.push({
          id: modelValue,
          group: "Shortcuts",
          label: currentName ?? "Shortcut",
          fullLabel: currentName ? `Run “${currentName}”` : "Run a Shortcut",
          hint: shortcuts.value ? "Not found" : undefined,
        });
      if (shortcuts.value && !shortcuts.value.length)
        all.push({
          id: NO_SHORTCUTS,
          group: "Shortcuts",
          label: "No Shortcuts yet",
          hint: "Make one in Shortcuts",
          keywords: "shortcuts",
        });
    }
    const group = "Switch profile";
    if (profiles) {
      for (const profile of state.value?.profiles ?? []) {
        // The list leaves it out too where nothing tells which program is in front.
        if (isGameProfile(profile) && !state.value?.followsPrograms) continue;
        all.push({
          id: `profile:${profile.id}`,
          group,
          label: profile.name,
          fullLabel: `Switch to ${profile.name}`,
          keywords: "to change",
        });
      }
      // A profile that's gone can't be picked again, but the action still says what it was.
      if (modelValue.startsWith("profile:") && !all.some((c) => c.id === modelValue)) {
        const name = state.value?.profiles.find((p) => `profile:${p.id}` === modelValue)?.name;
        all.push({
          id: modelValue,
          group,
          label: name ?? "Deleted profile",
          fullLabel: name ? `Switch to ${name}` : "Switch to a deleted profile",
        });
      }
    }
    all.push({ id: "none", group: "Other", label: "Do nothing", keywords: "off disable none" });
    return all;
  });

  const query = ref("");
  const groups = computed(() => {
    const typed = query.value.trim().toLowerCase();
    const words = typed.split(/\s+/).filter(Boolean);
    const found = choices.value.filter((choice) => {
      const text =
        `${choice.label} ${choice.group} ${choice.hint ?? ""} ${choice.keywords ?? ""}`.toLowerCase();
      return words.every((word) => text.includes(word));
    });
    if (typed) found.sort((a, b) => rank(a, typed) - rank(b, typed));
    const byGroup = new Map<string, Choice[]>();
    for (const choice of found)
      byGroup.set(choice.group, [...(byGroup.get(choice.group) ?? []), choice]);
    return [...byGroup].map(([name, list]) => ({ name, choices: list }));
  });

  const current = computed(() => {
    const { modelValue } = options();
    const choice = choices.value.find((c) => c.id === modelValue);
    const label = choice?.fullLabel ?? choice?.label.replace(/…$/, "");
    return { label: label ?? "Choose an action", hint: choice?.hint, group: choice?.group };
  });

  const nameOf = (id: string) => choices.value.find((c) => c.id === id)?.label;

  return { query, groups, current, nameOf, refreshShortcuts };
}
