import type { ButtonBinding } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";
import { describeAction, NOTHING } from "~/utils/actions";

/**
 * "Copy", or the gesture preset or radial menu it uses, which say what they do on their own pages. A button
 * following the base profile says so.
 */
export function describeBinding(binding: ButtonBinding): string {
  const state = useAgent().state.value;
  if (binding.mode === "inherit")
    return `Same as ${state?.profiles.find((p) => p.id === state.baseProfile)?.name ?? "Default"}`;
  if (binding.mode === "rose") {
    const menu = state?.roseMenus.find((m) => m.id === binding.menu);
    return menu ? `Radial · ${menu.name}` : "Radial · deleted menu";
  }
  if (binding.mode === "gesture")
    return state?.gesturePresets.find((p) => p.id === binding.preset)?.name ?? "Deleted preset";
  return describeAction(binding.action ?? NOTHING);
}
