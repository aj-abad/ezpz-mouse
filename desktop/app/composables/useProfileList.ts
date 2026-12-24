import type { InjectionKey, Ref } from "vue";

import type { ProfileSummary } from "~/composables/useAgent";

/** What the profiles list shares with its items; anything about a single profile belongs in the item. */
export interface ProfileListContext {
  /** The profile whose name is being edited in place. */
  renaming: Ref<string | null>;
  /** Adds a profile, copied from `source` when given, and opens it for naming. */
  create: (source?: ProfileSummary) => Promise<void>;
}

export const profileListKey: InjectionKey<ProfileListContext> = Symbol("profileList");
