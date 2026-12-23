import { OrnateDivider } from "../GameIcons";

export type AreaBannerKind = "zone" | "levelup" | "boss-slain";

export interface AreaBannerEvent {
  id: number;
  kind: AreaBannerKind;
  title: string;
  subtitle?: string;
}

interface Props {
  event: AreaBannerEvent | null;
}

export function AreaEventBanner({ event }: Props) {
  if (!event) return null;
  return (
    <div
      key={event.id}
      className={`area-event-banner kind-${event.kind}`}
      role="status"
      aria-live="polite"
    >
      <OrnateDivider className="area-event-divider" />
      <div className="area-event-title">{event.title}</div>
      {event.subtitle && <div className="area-event-subtitle">{event.subtitle}</div>}
      <OrnateDivider className="area-event-divider" />
    </div>
  );
}
