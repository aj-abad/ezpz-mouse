import type { ProfileSummary } from "~/composables/useAgent";

/** The profile every install starts with. */
export const DEFAULT_PROFILE_ID = "default";
/** The built-in profile fullscreen programs run; the agent always has one, last in its list. */
export const GAME_PROFILE_ID = "game";

export const isGameProfile = (profile: Pick<ProfileSummary, "id">) =>
  profile.id === GAME_PROFILE_ID;

/** The default and game profiles come with the app and keep their names. */
export const isRenamable = (profile: Pick<ProfileSummary, "id">) =>
  profile.id !== DEFAULT_PROFILE_ID && !isGameProfile(profile);

/** Whether a profile can be chosen by hand or by a button: it follows no programs and isn't the game profile. */
export const isSwitchable = (profile: Pick<ProfileSummary, "id" | "programs">) =>
  !profile.programs.length && !isGameProfile(profile);
