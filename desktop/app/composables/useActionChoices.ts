import type { ButtonAction, ShortcutInfo } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { presetAvailable, PRESETS } from "~/utils/actions";
import { keyLabel } from "~/utils/keys";
import { isGameProfile } from "~/utils/profiles";

/**
 * What an action can be picked from, in the column's list or a menu. An action is a preset such as "Copy", a saved
 * macro as "macro:<id>", a profile as "profile:<id>", a macOS Shortcut as "appleShortcut:<id>", something to open as
 * "open:app", "open:url" or "open:path", or one of the custom choices: "shortcut" (an inline combination), "hold" (a
 * keyboard key), and "none".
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
}

/** Choices whose keys are recorded next. */
export const needsKeys = (id: string) => id === "shortcut" || id === "hold";

export interface Choice {
  id: string;
  label: string;
  hint?: string;
  keywords?: string;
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

const KEYBOARD: Choice[] = [
  {
    id: "shortcut",
    label: "Keyboard shortcut…",
    hint: "This action",
    keywords: "custom keys press record combination chord once",
  },
  {
    id: "hold",
    label: "Keyboard key…",
    keywords: "custom act as modifier hold held keys down repeat",
  },
];

/** The choices, grouped and narrowed by `query`. */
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
    const { modelValue, currentName, allowHold, defaultLabel, inheritLabel, profiles } = options();
    const all: (Choice & { group: string })[] = defaultLabel
      ? [
          {
            id: "default",
            group: "This button",
            label: defaultLabel,
            hint: "default",
            keywords: "reset own",
          },
        ]
      : [];
    if (inheritLabel)
      all.push({
        id: "inherit",
        group: "This button",
        label: inheritLabel,
        hint: "Follows it",
        keywords: "inherit base default profile same follow",
      });
    for (const choice of KEYBOARD)
      if (allowHold || choice.id !== "hold") all.push({ ...choice, group: "Keyboard" });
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
          group: "Open",
          label: "Open app…",
          keywords: "launch program application start run",
        },
        {
          id: "open:url",
          group: "Open",
          label: "Open website…",
          keywords: "url link web browser address page",
        },
        {
          id: "open:path",
          group: "Open",
          label: "Open file or folder…",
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
          hint: "Shortcut",
          keywords: "shortcuts app automation run",
        });
      if (modelValue.startsWith("appleShortcut:") && !all.some((c) => c.id === modelValue))
        all.push({
          id: modelValue,
          group: "Shortcuts",
          label: currentName ?? "Shortcut",
          hint: shortcuts.value ? "Not found" : "Shortcut",
        });
      if (shortcuts.value && !shortcuts.value.length)
        all.push({
          id: "noShortcuts",
          group: "Shortcuts",
          label: "No Shortcuts yet",
          hint: "Make one in Shortcuts",
          keywords: "shortcuts",
        });
    }
    for (const macro of state.value?.macros ?? [])
      all.push({
        id: `macro:${macro.id}`,
        group: "Shared macros",
        label: macro.name,
        hint: "Shared",
        keywords: "macro saved sequence",
      });
    const group = "Profiles";
    if (profiles) {
      for (const profile of state.value?.profiles ?? []) {
        // The list leaves it out too where nothing tells which program is in front.
        if (isGameProfile(profile) && !state.value?.followsPrograms) continue;
        all.push({
          id: `profile:${profile.id}`,
          group,
          label: `Switch to ${profile.name}`,
          hint: "Profile",
          keywords: "profile change",
        });
      }
      // A profile that's gone can't be picked again, but the action still says what it was.
      if (modelValue.startsWith("profile:") && !all.some((c) => c.id === modelValue)) {
        const name = state.value?.profiles.find((p) => `profile:${p.id}` === modelValue)?.name;
        all.push({
          id: modelValue,
          group,
          label: name ? `Switch to ${name}` : "Switch to a deleted profile",
        });
      }
    }
    all.push({ id: "none", group: "Other", label: "Do nothing", keywords: "off disable none" });
    return all;
  });

  const query = ref("");
  const groups = computed(() => {
    const words = query.value.toLowerCase().split(/\s+/).filter(Boolean);
    const found = choices.value.filter((choice) => {
      const text =
        `${choice.label} ${choice.group} ${choice.hint ?? ""} ${choice.keywords ?? ""}`.toLowerCase();
      return words.every((word) => text.includes(word));
    });
    const byGroup = new Map<string, Choice[]>();
    for (const choice of found)
      byGroup.set(choice.group, [...(byGroup.get(choice.group) ?? []), choice]);
    return [...byGroup].map(([name, list]) => ({ name, choices: list }));
  });

  const current = computed(() => {
    const { modelValue } = options();
    const choice = choices.value.find((c) => c.id === modelValue);
    return { label: choice?.label.replace(/…$/, "") ?? "Choose an action", hint: choice?.hint };
  });

  const nameOf = (id: string) => choices.value.find((c) => c.id === id)?.label;

  return { query, groups, current, nameOf, refreshShortcuts };
}
