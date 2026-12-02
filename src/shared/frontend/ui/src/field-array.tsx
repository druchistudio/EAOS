import React, { useState, type ReactNode } from "react";
import type { FieldPath } from "./form-types";
import type { UseFormStateResult } from "./form-state";
import { composeClassNames } from "./form-control";

/** Operations for one array in the existing form state. */
export interface FieldArrayApi {
  readonly items: readonly unknown[];
  /** Stable identity for each current item. Not the array index. */
  readonly keys: readonly string[];
  append: (item: unknown) => boolean;
  insert: (index: number, item: unknown) => boolean;
  remove: (index: number) => boolean;
  move: (from: number, to: number) => boolean;
  replace: (index: number, item: unknown) => boolean;
  clear: () => boolean;
}

export interface FieldArrayProps<TValues extends Record<string, unknown>> {
  form: UseFormStateResult<TValues>;
  name: FieldPath;
  /**
   * Stable identity read from an item. When omitted, FieldArray keeps generated
   * keys across its own operations.
   */
  itemKey?: (item: unknown, index: number) => string;
  className?: string;
  children: (array: FieldArrayApi) => ReactNode;
}

function arrayValue(value: unknown): { readonly items: readonly unknown[]; readonly editable: boolean } {
  if (value === undefined) return { items: [], editable: true };
  if (Array.isArray(value)) return { items: value, editable: true };
  return { items: [], editable: false };
}

function uniqueKeys(values: readonly string[]): string[] {
  const seen = new Map<string, number>();
  return values.map((value) => {
    const count = seen.get(value) ?? 0;
    seen.set(value, count + 1);
    return count === 0 ? value : `${value}-${count}`;
  });
}

function cloneItem(item: unknown): unknown {
  if (Array.isArray(item)) return item.map((entry) => cloneItem(entry));
  if (item !== null && typeof item === "object") {
    const copy: Record<string, unknown> = {};
    for (const key of Object.keys(item)) copy[key] = cloneItem((item as Record<string, unknown>)[key]);
    return copy;
  }
  return item;
}

export function FieldArray<TValues extends Record<string, unknown>>({
  form,
  name,
  itemKey,
  className,
  children
}: FieldArrayProps<TValues>) {
  const { items, editable } = arrayValue(form.getField(name).value);
  const [storedKeys, setStoredKeys] = useState<string[]>(() => items.map((_, index) => `field-${index + 1}`));
  const serial = storedKeys.reduce((highest, key) => {
    const match = /^field-(\d+)$/.exec(key);
    const value = match ? Number(match[1]) : 0;
    return Math.max(highest, value);
  }, items.length);
  const keys = itemKey
    ? uniqueKeys(items.map((item, index) => itemKey(item, index)))
    : items.map((_, index) => storedKeys[index] ?? `field-${serial + index + 1}`);

  const remember = (next: string[]) => {
    if (!itemKey) setStoredKeys(next);
  };

  const api: FieldArrayApi = {
    items,
    keys,
    append: (item) => insertAt(items.length, item),
    insert: (index, item) => insertAt(index, item),
    remove: (index) => {
      if (!editable || !Number.isInteger(index) || index < 0 || index >= items.length) return false;
      const previousIndexes = items.flatMap((_, position) => (position === index ? [] : [position]));
      const accepted = form.reviseArray(name, items.filter((_, position) => position !== index), previousIndexes);
      if (accepted) remember(keys.filter((_, position) => position !== index));
      return accepted;
    },
    move: (from, to) => {
      if (!editable || !Number.isInteger(from) || !Number.isInteger(to)) return false;
      if (from < 0 || to < 0 || from >= items.length || to >= items.length || from === to) return false;
      const previousIndexes = items.map((_, index) => index);
      const [moved] = previousIndexes.splice(from, 1);
      if (moved === undefined) return false;
      previousIndexes.splice(to, 0, moved);
      const accepted = form.reviseArray(name, previousIndexes.map((index) => items[index]), previousIndexes);
      if (accepted) {
        const nextKeys = keys.slice();
        const [key] = nextKeys.splice(from, 1);
        if (key !== undefined) nextKeys.splice(to, 0, key);
        remember(nextKeys);
      }
      return accepted;
    },
    replace: (index, item) => {
      if (!editable || !Number.isInteger(index) || index < 0 || index >= items.length) return false;
      form.setValue(`${name}.${index}`, cloneItem(item));
      return true;
    },
    clear: () => {
      if (!editable) return false;
      const accepted = form.reviseArray(name, [], []);
      if (accepted) remember([]);
      return accepted;
    }
  };

  function insertAt(index: number, item: unknown): boolean {
    if (!editable || !Number.isInteger(index) || index < 0 || index > items.length) return false;
    const previousIndexes = items.flatMap((_, position) => (position === index ? [-1, position] : [position]));
    if (index === items.length) previousIndexes.push(-1);
    const next = items.flatMap((current, position) => (position === index ? [item, current] : [current]));
    if (index === items.length) next.push(item);
    const accepted = form.reviseArray(name, next, previousIndexes);
    if (accepted) {
      const key = itemKey ? itemKey(item, index) : `field-${serial + 1}`;
      const nextKeys = keys.flatMap((current, position) => (position === index ? [key, current] : [current]));
      if (index === items.length) nextKeys.push(key);
      remember(uniqueKeys(nextKeys));
    }
    return accepted;
  }

  return <div className={composeClassNames("grid min-w-0 max-w-full gap-2", className)}>{children(api)}</div>;
}
