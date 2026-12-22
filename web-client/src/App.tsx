import { useEffect, useState } from "react";
import { api, clearTokens, getAccessToken } from "./api/client";
import type { CatalogResponse, EnterWorldResponse, UserProfileDto } from "./api/types";
import { AuthScreen } from "./components/AuthScreen";
import { CharacterSelectScreen } from "./components/CharacterSelectScreen";
import { GameView } from "./components/GameView";

export function App() {
  const [booting, setBooting] = useState(true);
  const [user, setUser] = useState<UserProfileDto | null>(null);
  const [catalog, setCatalog] = useState<CatalogResponse | null>(null);
  const [activeSession, setActiveSession] = useState<EnterWorldResponse | null>(null);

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
      onLogout={async () => {
        await api.logout();
        setUser(null);
      }}
    />
  );
}
