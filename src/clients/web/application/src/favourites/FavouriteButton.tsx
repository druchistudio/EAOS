import { useState } from "react";
import { Button } from "@eaos/ui";
import {
  logicalScreen,
  toggleFavourite,
  type FavouriteScope
} from "./store";
import { useFavouriteDocument } from "./use-favourite-document";

export function FavouriteButton({
  scope,
  entityId,
  entityName,
  operation,
  listPath,
  createPath
}: {
  scope: FavouriteScope;
  entityId: string;
  entityName: string;
  operation: "list" | "create" | "edit" | "view";
  listPath: string;
  createPath: string;
}) {
  const document = useFavouriteDocument(scope);
  const screen = logicalScreen({ entityId, entityName, operation, listPath, createPath });
  const pressed = document[screen.group].some((item) => item.id === screen.entry.id);
  const [message, setMessage] = useState<string | null>(null);
  const groupLabel = screen.group === "reports" ? "Reports" : "Tasks";
  return (
    <span className="eaos-favourite-action" style={{ display: "inline-flex", alignItems: "center", gap: 6 }}>
      <Button
        type="button"
        size="sm"
        variant={pressed ? "secondary" : "ghost"}
        aria-pressed={pressed}
        aria-label={pressed ? "Remove from Favourites" : "Add to Favourite"}
        title={pressed ? "Remove from Favourites" : "Add to Favourite"}
        data-favourite-group={screen.group}
        onClick={() => {
          try {
            const added = toggleFavourite(scope, screen.group, screen.entry);
            setMessage(added ? `Added to ${groupLabel}.` : `Removed from ${groupLabel}.`);
          } catch {
            setMessage(`Could not update ${groupLabel}.`);
          }
        }}
      >
        <StarIcon filled={pressed} />
      </Button>
      {message ? <span role="status">{message}</span> : null}
    </span>
  );
}

function StarIcon({ filled }: { filled: boolean }) {
  return (
    <svg width="16" height="16" viewBox="0 0 24 24" aria-hidden="true" fill={filled ? "currentColor" : "none"} stroke="currentColor" strokeWidth="2">
      <path d="M12 3.5l2.4 4.9 5.4.8-3.9 3.8.9 5.4L12 16l-4.8 2.4.9-5.4L4.2 9.2l5.4-.8L12 3.5z" />
    </svg>
  );
}
