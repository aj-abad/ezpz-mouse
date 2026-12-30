import type { PanelId } from "~/utils/controlMap";

const PATHS = {
  profiles: "/",
  gestures: "/gestures",
  roses: "/radial-menus",
} as const;
type Page = keyof typeof PATHS;

/** The gesture preset and radial menu open on their pages; each page opens its first when none is. */
const openPreset = ref<string | null>(null);
const openRose = ref<string | null>(null);
/** The settings open on Profiles, a control's or the pointer's, kept while another page shows. */
const openControl = ref<PanelId | null>(null);
/** The haptic button's panel shows how the button feels, in place of what it does. */
const hapticsOpen = ref(false);

/** What each page has open, and moving between pages. */
export function usePage() {
  function goTo(to: Page, id?: string | null) {
    if (to === "gestures" && id) openPreset.value = id;
    if (to === "roses" && id) openRose.value = id;
    // Replaced, so the webview has no history for Back or Alt+Left to walk through.
    return navigateTo(PATHS[to], { replace: true });
  }
  return { openPreset, openRose, openControl, hapticsOpen, goTo };
}
