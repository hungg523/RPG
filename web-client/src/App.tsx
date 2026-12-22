import { lazy, Suspense, useEffect, useState } from "react";
import { api, clearTokens, getAccessToken } from "./api/client";
import type { CatalogResponse, EnterWorldResponse, UserProfileDto } from "./api/types";
import { AuthScreen } from "./components/AuthScreen";
import { CharacterSelectScreen } from "./components/CharacterSelectScreen";
import { GameView } from "./components/GameView";

const AdminConsoleScreen = lazy(() => import("./components/AdminConsoleScreen"));

export function App() {
  const [booting, setBooting] = useState(true);
  const [user, setUser] = useState<UserProfileDto | null>(null);
  const [catalog, setCatalog] = useState<CatalogResponse | null>(null);
  const [activeSession, setActiveSession] = useState<EnterWorldResponse | null>(null);
  const [showAdmin, setShowAdmin] = useState(() => window.location.pathname === "/admin");

  useEffect(() => {
    let cancelled = false;
    async function boot() {
      try {
        const cat = await api.getCatalog();
        if (!cancelled) setCatalog(cat);
      } catch {
        // catalog optional until API reachable
      }

      if (getAccessToken()) {
        try {
          const profile = await api.me();
          if (!cancelled) setUser(profile);
        } catch {
          clearTokens();
        }
      }
      if (!cancelled) setBooting(false);
    }
    void boot();
    return () => {
      cancelled = true;
    };
  }, []);

  if (booting) {
    return (
      <div className="screen-center">
        <div className="muted">Loading Ashwalker Online...</div>
      </div>
    );
  }

  if (!user) {
    return (
      <AuthScreen
        onAuthenticated={async (profile) => {
          setUser(profile);
          if (!catalog) {
            try {
              setCatalog(await api.getCatalog());
            } catch {
              // ignore
            }
          }
        }}
      />
    );
  }

  if (showAdmin) {
    return (
      <Suspense
        fallback={
          <div className="screen-center">
            <div className="muted">Loading Admin Console...</div>
          </div>
        }
      >
        <AdminConsoleScreen
          user={user}
          onBack={() => {
            setShowAdmin(false);
            if (window.location.pathname === "/admin") {
              window.history.replaceState(null, "", "/");
            }
          }}
        />
      </Suspense>
    );
  }

  if (activeSession) {
    return (
      <GameView
        initialSession={activeSession}
        userId={user.id}
        catalog={catalog}
        onExitToRoster={() => setActiveSession(null)}
      />
    );
  }

  return (
    <CharacterSelectScreen
      user={user}
      onEnterWorld={(session) => setActiveSession(session)}
      onOpenAdmin={() => {
        setShowAdmin(true);
        if (window.location.pathname !== "/admin") {
          window.history.replaceState(null, "", "/admin");
        }
      }}
      onLogout={async () => {
        await api.logout();
        setUser(null);
        setShowAdmin(false);
      }}
    />
  );
}
