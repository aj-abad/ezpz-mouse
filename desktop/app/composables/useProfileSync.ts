import { useAgent } from "~/composables/useAgent";
import { useProfileView } from "~/composables/useProfileView";
import { forgetUndo } from "~/composables/useUndo";

/** Keeps the profile shown and the undo history in step with the agent. Runs app-wide, as both outlive the pages. */
export function useProfileSync() {
  const { state, device } = useAgent();
  const { profile, view } = useProfileView();

  // The profile shown follows the chosen one when a button or another window changes it.
  watch(
    () => state.value?.selectedProfile,
    (now, before) => now && before && now !== before && view(now),
  );
  // Ctrl+Z puts back changes to the profile shown, on this mouse; changes to another one would be out of sight.
  watch([() => profile.value?.id, () => device.value?.productId], forgetUndo);
}
