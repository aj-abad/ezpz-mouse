import type { ProfileSummary } from "~/composables/useAgent";

/** The profile every install starts with. */
export const DEFAULT_PROFILE_ID = "default";
/** The built-in profile fullscreen programs run; the agent always has one, last in its list. */
export const GAME_PROFILE_ID = "game";

export const isGameProfile = (profile: Pick<ProfileSummary, "id">) =>
  profile.id === GAME_PROFILE_ID;

export const isDefaultProfile = (profile: Pick<ProfileSummary, "id">) =>
  profile.id === DEFAULT_PROFILE_ID;

/** The default and game profiles come with the app, so they keep their names and can't be deleted. */
export const isBuiltInProfile = (profile: Pick<ProfileSummary, "id">) =>
  isDefaultProfile(profile) || isGameProfile(profile);
