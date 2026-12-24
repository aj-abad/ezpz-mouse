<template>
  <div class="flex flex-col gap-2">
    <h3 class="text-xs font-medium text-ink-3">Exceptions</h3>
    <p class="text-xs leading-relaxed text-ink-3">
      These programs don't run this profile in fullscreen. Programs with a profile of their own
      always run that one instead.
    </p>
    <ProfilesProgramList
      :programs="state?.game.exceptions ?? []"
      label="Programs that don't run the game profile"
      @change="setExceptions" />
  </div>
</template>

<script setup lang="ts">
import { useAgent } from "~/composables/useAgent";

const { state, attempt } = useAgent();

const setExceptions = (programs: string[]) =>
  attempt("setGameExceptions", { programs }, "Couldn't change the exceptions");
</script>
