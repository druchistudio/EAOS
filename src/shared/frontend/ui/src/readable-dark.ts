import { paletteColor, utilityColor, type ThemeAppearanceProfile, type ThemeColor } from "@eaos/design-tokens";

/**
 * A non-mutating dark profile for the admin shell.
 * The published theme definition keeps its dark appearance as a clone of light.
 * This mapping is applied only when the selected mode resolves to dark.
 */
export function readableDarkAppearance(profile: ThemeAppearanceProfile): ThemeAppearanceProfile {
  const neutral = (shade: "50" | "300" | "400" | "700" | "800" | "900"): ThemeColor => paletteColor("neutral", shade);
  const primary = (shade: "700" | "800"): ThemeColor => paletteColor("primary", shade);
  const white = utilityColor("white");
  return {
    ...profile,
    semantic: {
      ...profile.semantic,
      background: neutral("900"),
      foreground: white,
      surface: neutral("800"),
      surfaceForeground: neutral("50"),
      mutedBackground: neutral("800"),
      mutedForeground: neutral("300"),
      border: neutral("700"),
      subtleBorder: neutral("800"),
      placeholderForeground: neutral("400"),
      selectionBackground: primary("800"),
      selectionForeground: white
    },
    navigation: {
      ...profile.navigation,
      topBar: {
        ...profile.navigation.topBar,
        background: neutral("800"),
        foreground: white,
        border: neutral("700")
      },
      sidebar: {
        ...profile.navigation.sidebar,
        background: neutral("800"),
        foreground: white,
        mutedText: neutral("400"),
        border: neutral("700")
      },
      rightPanel: {
        ...profile.navigation.rightPanel,
        background: neutral("800"),
        foreground: white,
        border: neutral("700")
      },
      rightPanelTabBar: {
        ...profile.navigation.rightPanelTabBar,
        background: neutral("900"),
        foreground: neutral("300"),
        unselectedForeground: neutral("300")
      },
      rightPanelSelectedTab: {
        ...profile.navigation.rightPanelSelectedTab,
        background: primary("700"),
        foreground: white
      },
      footer: {
        ...profile.navigation.footer,
        background: neutral("900"),
        foreground: neutral("300"),
        border: neutral("700")
      }
    },
    components: {
      ...profile.components,
      dialogTitleBackground: neutral("800"),
      dialogTitleForeground: white,
      tableHeaderBackground: neutral("800"),
      tableHeaderForeground: white,
      tableRowBackground: neutral("900"),
      tableAlternateRowBackground: neutral("800"),
      inputBackground: neutral("800"),
      inputForeground: white,
      inputBorder: neutral("700"),
      disabledBackground: neutral("800"),
      disabledForeground: neutral("300")
    }
  };
}
