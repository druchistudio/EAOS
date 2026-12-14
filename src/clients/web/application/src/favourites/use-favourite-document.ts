import { useEffect, useState } from "react";
import { emptyFavourites, FAVOURITES_EVENT, readFavourites, type FavouriteDocument, type FavouriteScope } from "./store";

const empty: FavouriteDocument = emptyFavourites();

export function useFavouriteDocument(scope: FavouriteScope | null): FavouriteDocument {
  const userId = scope?.userId ?? "";
  const applicationCode = scope?.applicationCode ?? "";
  const instanceId = scope?.instanceId ?? "";
  const [document, setDocument] = useState<FavouriteDocument>(() => scope ? readFavourites(scope) : empty);

  useEffect(() => {
    const refresh = () => setDocument(scope ? readFavourites(scope) : empty);
    refresh();
    window.addEventListener(FAVOURITES_EVENT, refresh);
    window.addEventListener("storage", refresh);
    return () => {
      window.removeEventListener(FAVOURITES_EVENT, refresh);
      window.removeEventListener("storage", refresh);
    };
  }, [scope, userId, applicationCode, instanceId]);

  return document;
}
