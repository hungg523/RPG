import { AlertTriangle, RotateCcw } from "lucide-react";
import { ApiError } from "../../api/client";

export const formatDateTime = (value: string | null | undefined): string =>
  value ? new Date(value).toLocaleString("en", { dateStyle: "short", timeStyle: "short" }) : "—";

export const formatNumber = (value: number | undefined | null): string =>
  (value ?? 0).toLocaleString("en");

export const formatBytes = (bytes: number | undefined | null): string => {
  const b = Math.max(0, bytes ?? 0);
  if (b < 1024) return `${b} B`;
  if (b < 1024 * 1024) return `${(b / 1024).toFixed(1)} KB`;
  return `${(b / (1024 * 1024)).toFixed(2)} MB`;
};

export const formatDuration = (totalSeconds: number | undefined | null): string => {
  const secs = Math.max(0, Math.floor(totalSeconds ?? 0));
  const days = Math.floor(secs / 86400);
  const hours = Math.floor((secs % 86400) / 3600);
  const mins = Math.floor((secs % 3600) / 60);
  const remSecs = secs % 60;
  if (days > 0) return `${days}d ${hours}h ${mins}m`;
  if (hours > 0) return `${hours}h ${mins}m`;
  if (mins > 0) return `${mins}m ${remSecs}s`;
  return `${remSecs}s`;
};

export const shortGuid = (value: string | null | undefined): string =>
  value ? value.slice(0, 8) : "—";

export function describeError(error: unknown): string {
  if (error instanceof ApiError) {
    if (error.status === 403) return "Admin role is required to access this resource.";
    if (error.status === 401) return "Session expired. Please sign in again.";
    return error.message || `Request failed (${error.status}).`;
  }
  if (error instanceof Error) return error.message;
  return "Request failed.";
}

export function AdminErrorState({ error, onRetry }: { error: unknown; onRetry: () => void }) {
  return (
    <div className="admin-state admin-state-error" role="alert">
      <div className="admin-state-copy">
        <AlertTriangle size={16} aria-hidden="true" />
        <span>{describeError(error)}</span>
      </div>
      <button type="button" onClick={onRetry}>
        <RotateCcw size={16} aria-hidden="true" /> Retry
      </button>
    </div>
  );
}

export function AdminLoadingSkeleton({ rows = 4 }: { rows?: number }) {
  return (
    <div className="admin-loading" aria-busy="true" aria-label="Loading server data">
      {Array.from({ length: rows }, (_, idx) => (
        <div className="admin-skeleton" key={idx} />
      ))}
    </div>
  );
}

export function AdminEmptyState({
  message,
  ctaLabel,
  onAction,
}: {
  message: string;
  ctaLabel?: string;
  onAction?: () => void;
}) {
  return (
    <div className="admin-state">
      <span>{message}</span>
      {ctaLabel && onAction && (
        <button type="button" onClick={onAction}>
          {ctaLabel}
        </button>
      )}
    </div>
  );
}

export function AdminConfirmBar({
  message,
  confirmLabel,
  busy,
  onConfirm,
  onCancel,
}: {
  message: string;
  confirmLabel: string;
  busy?: boolean;
  onConfirm: () => void;
  onCancel: () => void;
}) {
  return (
    <div className="admin-confirm-bar" role="alertdialog" aria-label="Confirm destructive action">
      <span className="admin-confirm-text">{message}</span>
      <div className="admin-confirm-actions">
        <button type="button" className="admin-btn-danger" disabled={busy} onClick={onConfirm}>
          {confirmLabel}
        </button>
        <button type="button" disabled={busy} onClick={onCancel}>
          Cancel
        </button>
      </div>
    </div>
  );
}
