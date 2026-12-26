<template>
  <div class="flex flex-col gap-2">
    <h3 class="text-xs font-medium text-ink-3">Programs</h3>
    <p class="text-xs leading-relaxed text-ink-3">
      {{
        profile.programs.length
          ? "Runs while one of these is in front, whichever profile is active."
          : "Choose programs to run this profile whenever they're in front."
      }}
    </p>
    <ProfilesProgramList
      :programs="profile.programs"
      label="Programs that run this profile"
      :taken-by="takenBy"
      @change="setPrograms" />
  </div>
</template>

<script setup lang="ts">
import type { ProfileSummary } from "~/composables/useAgent";
import { useAgent } from "~/composables/useAgent";

const { profile } = defineProps<{ profile: ProfileSummary }>();
const { state, attempt } = useAgent();

const takenBy = (id: string) =>
  state.value?.profiles.find((p) => p.id !== profile.id && p.programs.includes(id))?.name;

async function setPrograms(next: string[]) {
  const first = !profile.programs.length && next.length > 0;
  const { id } = profile;
  const done = await attempt(
    "setProfilePrograms",
    { id, programs: next },
    "Couldn't change the programs",
  );
  // New profiles are given an icon, which would otherwise hide the program's; another can still be chosen after.
  if (done && first)
    await attempt("setProfileIcon", { id, icon: null }, "Couldn't change the icon");
}
</script>
