import type { PanelId } from "~/utils/controlMap";

const PATHS = {
  profiles: "/",
  gestures: "/gestures",
  roses: "/radial-menus",
  macros: "/macros",
} as const;
type Page = keyof typeof PATHS;

/** The gesture preset, radial menu and macro open on their pages; each page opens its first when none is. */
const openPreset = ref<string | null>(null);
const openRose = ref<string | null>(null);
const openMacro = ref<string | null>(null);
/** The settings open on Profiles, a control's or the pointer's, kept while another page shows. */
const openControl = ref<PanelId | null>(null);

/** What each page has open, and moving between pages. */
export function usePage() {
  function goTo(to: Page, id?: string | null) {
    if (to === "gestures" && id) openPreset.value = id;
    if (to === "roses" && id) openRose.value = id;
    if (to === "macros" && id) openMacro.value = id;
    // Replaced, so the webview has no history for Back or Alt+Left to walk through.
    return navigateTo(PATHS[to], { replace: true });
  }
  return { openPreset, openRose, openMacro, openControl, goTo };
}
