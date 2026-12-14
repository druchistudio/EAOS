import { createContext, useContext, useEffect, useRef, type ReactNode } from "react";

const NavigationHostContext = createContext<((menu: ReactNode) => void) | null>(null);

export function NavigationHostProvider({
  value,
  children
}: {
  value: (menu: ReactNode) => void;
  children: ReactNode;
}) {
  return <NavigationHostContext.Provider value={value}>{children}</NavigationHostContext.Provider>;
}

/** Places the shared menu in the shell sidebar when a host is present. */
export function useShellNavigation(menu: ReactNode, enabled: boolean, revision: string) {
  const setMenu = useContext(NavigationHostContext);
  const menuRef = useRef(menu);
  menuRef.current = menu;
  useEffect(() => {
    if (!setMenu) return;
    setMenu(enabled ? menuRef.current : null);
    return () => setMenu(null);
  }, [setMenu, enabled, revision]);
  return setMenu !== null;
}
