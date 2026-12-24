declare module "#app" {
  interface PageMeta {
    title?: string;
    description?: string;
    /** The page handles Ctrl+Z itself, so the app-wide shortcut leaves it alone. */
    ownUndo?: boolean;
  }
}

export {};
