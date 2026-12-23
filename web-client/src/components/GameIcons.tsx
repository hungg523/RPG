import type { SVGProps } from "react";

interface GameIconProps extends SVGProps<SVGSVGElement> {
  size?: number;
}

function baseProps(size: number, props: SVGProps<SVGSVGElement>): SVGProps<SVGSVGElement> {
  return {
    width: size,
    height: size,
    viewBox: "0 0 24 24",
    fill: "none",
    xmlns: "http://www.w3.org/2000/svg",
    "aria-hidden": true,
    ...props,
  };
}

/** Ashwalker winged ash-ember emblem */
export function CrestIcon({ size = 24, ...props }: GameIconProps) {
  return (
    <svg {...baseProps(size, props)}>
      <path
        d="M12 2L15.2 6.8L21 5.6L17.4 11L20 15.8L14.2 14.8L12 22L9.8 14.8L4 15.8L6.6 11L3 5.6L8.8 6.8L12 2Z"
        fill="currentColor"
        fillOpacity="0.22"
        stroke="currentColor"
        strokeWidth="1.4"
        strokeLinejoin="round"
      />
      <path
        d="M12 5.4L14.1 10.6L12 17.6L9.9 10.6L12 5.4Z"
        fill="currentColor"
      />
      <circle cx="12" cy="10.8" r="1.4" fill="var(--bg-void)" fillOpacity="0.65" />
    </svg>
  );
}

/** Swirling arcane town portal rift with rune ring */
export function TownPortalIcon({ size = 20, ...props }: GameIconProps) {
  return (
    <svg {...baseProps(size, props)}>
      <ellipse cx="12" cy="12" rx="8.2" ry="9.4" stroke="currentColor" strokeWidth="1.4" strokeOpacity="0.7" />
      <ellipse cx="12" cy="12" rx="5.5" ry="7.2" fill="currentColor" fillOpacity="0.2" stroke="currentColor" strokeWidth="1.3" strokeDasharray="3 2" />
      <path
        d="M12 6.8C14.2 8.2 15 10.2 14.2 12.2C13.6 13.7 11.7 14.6 10.4 13.4C9.4 12.4 9.7 10.7 11.1 10.1C12.2 9.6 13 10.6 12.4 11.6"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
      />
      <circle cx="12" cy="2.6" r="1" fill="currentColor" />
      <circle cx="12" cy="21.4" r="1" fill="currentColor" />
    </svg>
  );
}

/** Ornate cracked dark-fantasy skull with ember glow */
export function DeathSkullIcon({ size = 56, ...props }: GameIconProps) {
  return (
    <svg {...baseProps(size, props)}>
      <path
        d="M12 2.4C6.8 2.4 3.5 6.1 3.5 10.6C3.5 13.4 4.9 15.6 7 16.9L7.4 20.4C7.5 21.1 8.1 21.6 8.8 21.6H15.2C15.9 21.6 16.5 21.1 16.6 20.4L17 16.9C19.1 15.6 20.5 13.4 20.5 10.6C20.5 6.1 17.2 2.4 12 2.4Z"
        fill="currentColor"
        fillOpacity="0.2"
        stroke="currentColor"
        strokeWidth="1.35"
        strokeLinejoin="round"
      />
      <path d="M12 2.6L11.1 6.2L12.7 8.4L11.8 10.6" stroke="currentColor" strokeWidth="1.1" strokeOpacity="0.7" strokeLinecap="round" strokeLinejoin="round" />
      <path d="M6.8 11.2C7.4 9.7 9.6 9.6 10.5 11.3C10.1 13.1 7.6 13.4 6.8 11.2Z" fill="currentColor" />
      <path d="M17.2 11.2C16.6 9.7 14.4 9.6 13.5 11.3C13.9 13.1 16.4 13.4 17.2 11.2Z" fill="currentColor" />
      <path d="M12 13.2L10.7 15.6H13.3L12 13.2Z" fill="currentColor" fillOpacity="0.85" />
      <path d="M9.6 18.2V21.4M12 18.2V21.4M14.4 18.2V21.4" stroke="currentColor" strokeWidth="1.2" strokeLinecap="round" strokeOpacity="0.85" />
    </svg>
  );
}

/** Adventurer leather/brass satchel */
export function SatchelIcon({ size = 16, ...props }: GameIconProps) {
  return (
    <svg {...baseProps(size, props)}>
      <path d="M8.5 7V5.4C8.5 3.9 9.9 3 12 3C14.1 3 15.5 3.9 15.5 5.4V7" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" />
      <path
        d="M4.5 7.6C4.5 6.8 5.2 6.2 6 6.2H18C18.8 6.2 19.5 6.8 19.5 7.6V17.6C19.5 19.2 18.2 20.5 16.6 20.5H7.4C5.8 20.5 4.5 19.2 4.5 17.6V7.6Z"
        fill="currentColor"
        fillOpacity="0.22"
        stroke="currentColor"
        strokeWidth="1.4"
      />
      <path d="M4.5 10.6C7.6 12.2 16.4 12.2 19.5 10.6" stroke="currentColor" strokeWidth="1.4" />
      <rect x="10.2" y="11" width="3.6" height="4.2" rx="0.8" fill="currentColor" />
    </svg>
  );
}

/** Forged knight/ashwalker visor helm */
export function HeroHelmIcon({ size = 16, ...props }: GameIconProps) {
  return (
    <svg {...baseProps(size, props)}>
      <path
        d="M12 2.5L18.2 5.4L19 11.4C19 15.6 16 19.4 12 21.4C8 19.4 5 15.6 5 11.4L5.8 5.4L12 2.5Z"
        fill="currentColor"
        fillOpacity="0.22"
        stroke="currentColor"
        strokeWidth="1.4"
        strokeLinejoin="round"
      />
      <path d="M12 2.8V10.6M6.8 10.8H17.2" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" />
      <path d="M8.5 13.4L10.8 14.5M15.5 13.4L13.2 14.5M12 14.2V19.6" stroke="currentColor" strokeWidth="1.3" strokeLinecap="round" />
    </svg>
  );
}

/** Parchment compass rose */
export function WorldMapIcon({ size = 16, ...props }: GameIconProps) {
  return (
    <svg {...baseProps(size, props)}>
      <circle cx="12" cy="12" r="8.6" stroke="currentColor" strokeWidth="1.35" strokeOpacity="0.72" />
      <circle cx="12" cy="12" r="6.2" stroke="currentColor" strokeWidth="0.9" strokeOpacity="0.4" />
      <path d="M12 3L14.2 9.8L21 12L14.2 14.2L12 21L9.8 14.2L3 12L9.8 9.8L12 3Z" fill="currentColor" fillOpacity="0.28" stroke="currentColor" strokeWidth="1.15" strokeLinejoin="round" />
      <path d="M12 4.6L13.5 10.5L12 12L10.5 10.5L12 4.6Z" fill="currentColor" />
    </svg>
  );
}

/** Gilded merchant scales */
export function MarketScalesIcon({ size = 16, ...props }: GameIconProps) {
  return (
    <svg {...baseProps(size, props)}>
      <path d="M12 3.5V19.5M8 20H16M5 7.5H19" stroke="currentColor" strokeWidth="1.45" strokeLinecap="round" />
      <path d="M5.5 7.8L3.4 13.2H7.6L5.5 7.8Z" fill="currentColor" fillOpacity="0.32" stroke="currentColor" strokeWidth="1.2" strokeLinejoin="round" />
      <path d="M18.5 7.8L16.4 13.2H20.6L18.5 7.8Z" fill="currentColor" fillOpacity="0.32" stroke="currentColor" strokeWidth="1.2" strokeLinejoin="round" />
      <circle cx="12" cy="4.4" r="1.4" fill="currentColor" />
    </svg>
  );
}

/** Alchemical brazier flame */
export function CrucibleFlameIcon({ size = 16, ...props }: GameIconProps) {
  return (
    <svg {...baseProps(size, props)}>
      <path
        d="M12 2.8C12 5.9 15.6 7.5 15.6 10.9C15.6 13.1 14 14.8 12 14.8C10 14.8 8.4 13.1 8.4 10.9C8.4 9.5 9.1 8.4 10 7.4C9.8 9.2 10.8 10.1 11.4 10.1C11.1 7.6 12 5 12 2.8Z"
        fill="currentColor"
      />
      <path
        d="M5.6 15.2H18.4L17 19.6C16.8 20.2 16.2 20.6 15.5 20.6H8.5C7.8 20.6 7.2 20.2 7 19.6L5.6 15.2Z"
        fill="currentColor"
        fillOpacity="0.28"
        stroke="currentColor"
        strokeWidth="1.35"
        strokeLinejoin="round"
      />
      <path d="M4.5 15.2H19.5" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" />
    </svg>
  );
}

/** Forged iron gear rune */
export function CogRuneIcon({ size = 16, ...props }: GameIconProps) {
  return (
    <svg {...baseProps(size, props)}>
      <path
        d="M10.4 3H13.6L14.2 5.6L16.4 6.8L18.8 5.6L20.4 8.3L18.3 10.1V13.9L20.4 15.7L18.8 18.4L16.4 17.2L14.2 18.4L13.6 21H10.4L9.8 18.4L7.6 17.2L5.2 18.4L3.6 15.7L5.7 13.9V10.1L3.6 8.3L5.2 5.6L7.6 6.8L9.8 5.6L10.4 3Z"
        fill="currentColor"
        fillOpacity="0.2"
        stroke="currentColor"
        strokeWidth="1.35"
        strokeLinejoin="round"
      />
      <circle cx="12" cy="12" r="3.4" stroke="currentColor" strokeWidth="1.4" />
      <circle cx="12" cy="12" r="1.2" fill="currentColor" />
    </svg>
  );
}

/** Iron sanctuary exit arch */
export function GateExitIcon({ size = 16, ...props }: GameIconProps) {
  return (
    <svg {...baseProps(size, props)}>
      <path
        d="M5 20V10.4C5 6.4 8.1 3.4 12 3.4C15.9 3.4 19 6.4 19 10.4V20"
        fill="currentColor"
        fillOpacity="0.16"
        stroke="currentColor"
        strokeWidth="1.5"
        strokeLinecap="round"
      />
      <path d="M9 20V11C9 9.2 10.3 7.8 12 7.8C13.7 7.8 15 9.2 15 11V20" stroke="currentColor" strokeWidth="1.3" />
      <path d="M3.5 20H20.5M12 7.8V20" stroke="currentColor" strokeWidth="1.3" strokeLinecap="round" />
    </svg>
  );
}

/** Engraved horizontal brass line with central diamond crest */
export function OrnateDivider({ className }: { className?: string }) {
  return (
    <div className={className ? `ornate-divider ${className}` : "ornate-divider"} aria-hidden="true">
      <span className="ornate-divider-line left" />
      <svg width="20" height="12" viewBox="0 0 20 12" fill="none" xmlns="http://www.w3.org/2000/svg">
        <path d="M10 1L14.5 6L10 11L5.5 6L10 1Z" fill="currentColor" fillOpacity="0.28" stroke="currentColor" strokeWidth="1.2" />
        <path d="M10 3.6L12 6L10 8.4L8 6L10 3.6Z" fill="currentColor" />
        <path d="M1 6H4.2M15.8 6H19" stroke="currentColor" strokeWidth="1.1" strokeLinecap="round" />
      </svg>
      <span className="ornate-divider-line right" />
    </div>
  );
}

/** Engraved kite shield for immunity / respawn ward */
export function ImmuneShieldIcon({ size = 14, ...props }: GameIconProps) {
  return (
    <svg {...baseProps(size, props)}>
      <path
        d="M12 2.5L19 5.5V11.2C19 15.8 15.9 19.6 12 21.5C8.1 19.6 5 15.8 5 11.2V5.5L12 2.5Z"
        fill="currentColor"
        fillOpacity="0.24"
        stroke="currentColor"
        strokeWidth="1.4"
        strokeLinejoin="round"
      />
      <path d="M12 5.4V18.4M7.8 10.6H16.2" stroke="currentColor" strokeWidth="1.2" strokeOpacity="0.85" />
    </svg>
  );
}

/** Engraved obsidian spire tower */
export function SpireTowerIcon({ size = 16, ...props }: GameIconProps) {
  return (
    <svg {...baseProps(size, props)}>
      <path
        d="M12 2L15.4 8.2L14.6 19.5H9.4L8.6 8.2L12 2Z"
        fill="currentColor"
        fillOpacity="0.24"
        stroke="currentColor"
        strokeWidth="1.4"
        strokeLinejoin="round"
      />
      <path d="M7 20.5H17M10.2 10.5H13.8M10.4 14.5H13.6" stroke="currentColor" strokeWidth="1.3" strokeLinecap="round" />
      <circle cx="12" cy="7.2" r="1.2" fill="currentColor" />
    </svg>
  );
}

/** Engraved war pennant / abandon flag */
export function BannerFlagIcon({ size = 14, ...props }: GameIconProps) {
  return (
    <svg {...baseProps(size, props)}>
      <path d="M6 3V21" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" />
      <path
        d="M6 4H18.5L15.5 8.5L18.5 13H6V4Z"
        fill="currentColor"
        fillOpacity="0.26"
        stroke="currentColor"
        strokeWidth="1.3"
        strokeLinejoin="round"
      />
    </svg>
  );
}

/** Radiant four-point ember star for live events */
export function EventSparkIcon({ size = 13, ...props }: GameIconProps) {
  return (
    <svg {...baseProps(size, props)}>
      <path
        d="M12 2.2L14.4 9.6L21.8 12L14.4 14.4L12 21.8L9.6 14.4L2.2 12L9.6 9.6L12 2.2Z"
        fill="currentColor"
        fillOpacity="0.3"
        stroke="currentColor"
        strokeWidth="1.3"
        strokeLinejoin="round"
      />
      <circle cx="12" cy="12" r="1.6" fill="currentColor" />
    </svg>
  );
}

/** Engraved herald war horn for server announcements */
export function HeraldHornIcon({ size = 14, ...props }: GameIconProps) {
  return (
    <svg {...baseProps(size, props)}>
      <path
        d="M4 10.5L16.5 5.2V18.8L4 13.5V10.5Z"
        fill="currentColor"
        fillOpacity="0.24"
        stroke="currentColor"
        strokeWidth="1.35"
        strokeLinejoin="round"
      />
      <path d="M19 8.2C20.2 9.4 20.2 14.6 19 15.8" stroke="currentColor" strokeWidth="1.4" strokeLinecap="round" />
      <path d="M6.8 14.6L8.2 19H11L9.6 15.6" stroke="currentColor" strokeWidth="1.25" strokeLinejoin="round" />
    </svg>
  );
}

/** Rolled chat parchment scroll */
export function ChatScrollIcon({ size = 14, ...props }: GameIconProps) {
  return (
    <svg {...baseProps(size, props)}>
      <path
        d="M4 5.5C4 4.7 4.7 4 5.5 4H18.5C19.3 4 20 4.7 20 5.5V14.5C20 15.3 19.3 16 18.5 16H10.5L6 19.8V16H5.5C4.7 16 4 15.3 4 14.5V5.5Z"
        fill="currentColor"
        fillOpacity="0.22"
        stroke="currentColor"
        strokeWidth="1.35"
        strokeLinejoin="round"
      />
      <path d="M8 8.4H16M8 11.8H13.2" stroke="currentColor" strokeWidth="1.3" strokeLinecap="round" />
    </svg>
  );
}

/** Wax-sealed arrow glyph for sending messages */
export function SendArrowIcon({ size = 14, ...props }: GameIconProps) {
  return (
    <svg {...baseProps(size, props)}>
      <path
        d="M3.5 12L20.5 4.2L15.4 19.8L11.2 13.4L3.5 12Z"
        fill="currentColor"
        fillOpacity="0.26"
        stroke="currentColor"
        strokeWidth="1.35"
        strokeLinejoin="round"
      />
      <path d="M20.5 4.2L11.2 13.4" stroke="currentColor" strokeWidth="1.2" />
    </svg>
  );
}

/** Iron padlock rune for private instances */
export function LockRuneIcon({ size = 11, ...props }: GameIconProps) {
  return (
    <svg {...baseProps(size, props)}>
      <path d="M8 10V7.5C8 5.3 9.8 3.5 12 3.5C14.2 3.5 16 5.3 16 7.5V10" stroke="currentColor" strokeWidth="1.5" strokeLinecap="round" />
      <rect x="5.5" y="10" width="13" height="10.2" rx="1.6" fill="currentColor" fillOpacity="0.24" stroke="currentColor" strokeWidth="1.35" />
      <circle cx="12" cy="14.6" r="1.4" fill="currentColor" />
    </svg>
  );
}

/** Twin crossed spears & shield emblem for party/channel players */
export function PartyBannerIcon({ size = 14, ...props }: GameIconProps) {
  return (
    <svg {...baseProps(size, props)}>
      <path d="M4.5 4.5L19.5 19.5M19.5 4.5L4.5 19.5" stroke="currentColor" strokeWidth="1.35" strokeLinecap="round" strokeOpacity="0.7" />
      <path
        d="M12 4L17 6.5V12C17 15.2 14.8 18 12 19.6C9.2 18 7 15.2 7 12V6.5L12 4Z"
        fill="currentColor"
        fillOpacity="0.28"
        stroke="currentColor"
        strokeWidth="1.35"
        strokeLinejoin="round"
      />
    </svg>
  );
}
