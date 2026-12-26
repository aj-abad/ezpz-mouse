import type { ButtonBinding, ProfileSummary, ThumbWheelSettings } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";

/** The profile being edited, which can differ from the active one and the one running. */
const viewedId = ref<string | null>(null);

/** The profile the Profiles page shows and edits, and requests aimed at it. */
export function useProfileView() {
  const { state } = useAgent();

  const profile = computed<ProfileSummary | null>(() => {
    const s = state.value;
    if (!s) return null;
    return (
      s.profiles.find((p) => p.id === viewedId.value) ??
      s.profiles.find((p) => p.id === s.selectedProfile) ??
      s.profiles[0] ??
      null
    );
  });

  const bindings = computed<ButtonBinding[]>(() => profile.value?.bindings ?? []);
  const thumbWheel = computed<ThumbWheelSettings | null>(() => profile.value?.thumbWheel ?? null);

  /** Where `setBindings` and `setThumbWheel` go, fixed when they're made so a later switch can't redirect them. */
  const target = () => ({ profile: profile.value?.id });

  const view = (id: string) => (viewedId.value = id);

  return { profile, bindings, thumbWheel, target, view };
}
