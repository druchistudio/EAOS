import { act, renderHook } from "@testing-library/react";
import { describe, expect, it, vi } from "vitest";
import { useFormState, type SyncValidateField, type ValidateField, type ValidateForm } from "@eaos/ui";

function issue(path: string, code: string, message: string) {
  return { path, code, message };
}

function required(path: string): SyncValidateField<unknown> {
  return (value) => {
    if (typeof value === "string" && value.trim() !== "") return [];
    return [issue(path, "required", `${path} is required.`)];
  };
}

describe("useFormState", () => {
  it("keeps a copy of the initial values and reports a clean field", () => {
    const initialValues = { email: "ada@example.com", count: 1 };
    const { result } = renderHook(() => useFormState({ initialValues }));

    expect(result.current.values).toEqual({ email: "ada@example.com", count: 1 });
    expect(result.current.values).not.toBe(initialValues);
    expect(result.current.dirty).toBe(false);
    expect(result.current.submitting).toBe(false);
    expect(result.current.submitted).toBe(false);
    expect(result.current.validating).toBe(false);
    expect(result.current.getField("email")).toEqual({
      value: "ada@example.com",
      initialValue: "ada@example.com",
      dirty: false,
      touched: false,
      pending: false,
      issues: []
    });

    act(() => result.current.setValue("count", 2));
    expect(result.current.values.count).toBe(2);
    expect(initialValues.count).toBe(1);
  });

  it("updates a nested object without changing siblings or the caller's object", () => {
    const initialValues = { address: { city: "Paris", country: "FR" }, title: "Hello" };
    const { result } = renderHook(() => useFormState({ initialValues }));

    act(() => result.current.setValue("address.city", "Lyon"));

    expect(result.current.values.address).toEqual({ city: "Lyon", country: "FR" });
    expect(initialValues.address).toEqual({ city: "Paris", country: "FR" });
    expect(result.current.getField("address.city").value).toBe("Lyon");
    expect(result.current.getField("address.postal").value).toBeUndefined();
    act(() => result.current.setValue("title.extra", "x"));
    expect(result.current.values.title).toBe("Hello");
  });

  it("updates an array item and keeps the other item", () => {
    const { result } = renderHook(() => useFormState({
      initialValues: { items: [{ name: "Ada", qty: 1 }, { name: "Grace", qty: 2 }] }
    }));
    const sibling = result.current.values.items[1];

    act(() => result.current.setValue("items.0.name", "Cleo"));

    expect(result.current.values.items[0]).toEqual({ name: "Cleo", qty: 1 });
    expect(result.current.values.items[1]).toBe(sibling);
    expect(result.current.getField("items.0.name").value).toBe("Cleo");
  });

  it("tracks dirty state until the initial value is restored", () => {
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "ada@example.com", address: { city: "Paris", country: "FR" } }
    }));

    act(() => result.current.setValue("email", "grace@example.com"));
    expect(result.current.dirty).toBe(true);
    expect(result.current.getField("email").dirty).toBe(true);

    act(() => result.current.setValue("email", "ada@example.com"));
    expect(result.current.dirty).toBe(false);
    expect(result.current.getField("email").dirty).toBe(false);

    act(() => result.current.setValue("address", { city: "Paris", country: "FR" }));
    expect(result.current.dirty).toBe(false);
  });

  it("marks a field touched on blur or explicit touch", () => {
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "" },
      fields: { email: { validate: required("email") } }
    }));

    act(() => result.current.touch("email"));
    expect(result.current.getField("email").touched).toBe(true);
    expect(result.current.getField("email").issues).toEqual([]);

    act(() => result.current.blur("name"));
    expect(result.current.getField("name").touched).toBe(true);
  });

  it("validates on submit and revalidates a field after it has an issue", async () => {
    const onSubmit = vi.fn();
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "" },
      fields: { email: { validate: required("email") } },
      onSubmit
    }));

    act(() => result.current.setValue("email", ""));
    act(() => result.current.blur("email"));
    expect(result.current.issues).toEqual({});

    let accepted = true;
    await act(async () => {
      accepted = await result.current.submit();
    });
    expect(accepted).toBe(false);
    expect(onSubmit).not.toHaveBeenCalled();
    expect(result.current.issues.email).toEqual([issue("email", "required", "email is required.")]);
    expect(result.current.submitting).toBe(false);
    expect(result.current.submitted).toBe(false);

    act(() => result.current.setValue("email", "ada@example.com"));
    expect(result.current.issues).toEqual({});
    expect(result.current.getField("email").issues).toEqual([]);
  });

  it("validates on change when that mode is selected", () => {
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "ada@example.com" },
      mode: "change",
      fields: { email: { validate: required("email") } }
    }));

    act(() => result.current.setValue("email", " "));
    expect(result.current.issues.email).toEqual([issue("email", "required", "email is required.")]);
  });

  it("validates on blur only when that mode is selected", () => {
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "ada@example.com" },
      mode: "blur",
      fields: { email: { validate: required("email") } }
    }));

    act(() => result.current.setValue("email", ""));
    expect(result.current.issues).toEqual({});
    act(() => result.current.blur("email"));
    expect(result.current.getField("email").touched).toBe(true);
    expect(result.current.issues.email).toEqual([issue("email", "required", "email is required.")]);
  });

  it("keeps multiple issues and collects every validated field", () => {
    const emailIssues: SyncValidateField<unknown> = () => [
      issue("email", "required", "Email is required."),
      issue("email", "format", "Email is not valid.")
    ];
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "", name: "" },
      fields: {
        email: { validate: emailIssues },
        name: { validate: required("name") }
      }
    }));

    act(() => {
      void result.current.submit();
    });

    expect(result.current.issues.email).toEqual([
      issue("email", "required", "Email is required."),
      issue("email", "format", "Email is not valid.")
    ]);
    expect(result.current.issues.name).toEqual([issue("name", "required", "name is required.")]);
    expect(result.current.getField("email").issues).toHaveLength(2);
  });

  it("resets values, touch, issues, and submission flags", () => {
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "" },
      fields: { email: { validate: required("email") } }
    }));

    act(() => {
      result.current.setValue("email", "changed");
      result.current.touch("email");
      void result.current.submit();
    });
    expect(result.current.dirty).toBe(true);
    expect(result.current.getField("email").touched).toBe(true);

    act(() => result.current.reset());

    expect(result.current.values).toEqual({ email: "" });
    expect(result.current.dirty).toBe(false);
    expect(result.current.getField("email").touched).toBe(false);
    expect(result.current.getField("email").value).toBe("");
    expect(result.current.getField("email").initialValue).toBe("");
    expect(result.current.issues).toEqual({});
    expect(result.current.submitting).toBe(false);
    expect(result.current.submitted).toBe(false);
  });

  it("ignores later initialValues prop changes so typed values are not overwritten", () => {
    const { result, rerender } = renderHook(
      ({ initialValues }) => useFormState({ initialValues }),
      { initialProps: { initialValues: { email: "", person: "ada" } } }
    );

    act(() => {
      result.current.setValue("email", "grace@example.com");
      result.current.setValue("person", "grace");
    });
    expect(result.current.values).toEqual({ email: "grace@example.com", person: "grace" });

    rerender({ initialValues: { email: "", person: "ada" } });
    expect(result.current.values).toEqual({ email: "grace@example.com", person: "grace" });
    expect(result.current.dirty).toBe(true);
  });

  it("submits valid values and does not let the callback mutate form state", async () => {
    let received = "";
    const onSubmit = vi.fn((values: { email: string }) => {
      received = values.email;
      values.email = "mutated";
    });
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "ada@example.com" },
      fields: { email: { validate: required("email") } },
      onSubmit
    }));

    let accepted = false;
    await act(async () => {
      accepted = await result.current.submit();
    });

    expect(accepted).toBe(true);
    expect(received).toBe("ada@example.com");
    expect(onSubmit).toHaveBeenCalledOnce();
    expect(result.current.values.email).toBe("ada@example.com");
    expect(result.current.submitted).toBe(true);
    expect(result.current.submitting).toBe(false);
    expect(result.current.validating).toBe(false);
  });

  it("stays submitting while an application callback is still running", async () => {
    let release = () => {};
    const onSubmit = () => new Promise<void>((resolve) => {
      release = resolve;
    });
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "ada@example.com" },
      onSubmit
    }));
    let pending: Promise<boolean> = Promise.resolve(false);

    act(() => {
      pending = result.current.submit();
    });

    expect(result.current.submitting).toBe(true);
    expect(result.current.submitted).toBe(false);

    await act(async () => {
      release();
      await pending;
    });

    expect(result.current.submitting).toBe(false);
    expect(result.current.submitted).toBe(true);
  });

  it("rejects a failing callback without creating field issues", async () => {
    const onSubmit = vi.fn(() => Promise.reject(new Error("save failed")));
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "ada@example.com" },
      onSubmit
    }));

    await expect(act(async () => {
      await result.current.submit();
    })).rejects.toThrow("save failed");

    expect(onSubmit).toHaveBeenCalledOnce();
    expect(result.current.issues).toEqual({});
    expect(result.current.submitting).toBe(false);
    expect(result.current.submitted).toBe(false);
  });

  it("awaits a promise result instead of rejecting it as unsupported", async () => {
    const onSubmit = vi.fn();
    const validate: ValidateField<unknown> = () => Promise.resolve([]);
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "ada@example.com" },
      fields: { email: { validate } },
      onSubmit
    }));

    let accepted = false;
    await act(async () => {
      accepted = await result.current.submit();
    });

    expect(accepted).toBe(true);
    expect(onSubmit).toHaveBeenCalledOnce();
    expect(result.current.submitted).toBe(true);
    expect(result.current.getField("email").pending).toBe(false);
    expect(result.current.validating).toBe(false);
    expect(result.current.issues.email?.[0]?.code).not.toBe("async-not-supported");
  });

  it("registers a field binding and updates that field", () => {
    const { result } = renderHook(() => {
      const form = useFormState({ initialValues: { email: "ada@example.com" } });
      return { form, email: form.register("email") };
    });

    expect(result.current.email.name).toBe("email");
    expect(result.current.email.value).toBe("ada@example.com");
    act(() => result.current.email.onValueChange("grace@example.com"));
    expect(result.current.form.values.email).toBe("grace@example.com");
    act(() => result.current.email.onBlur());
    expect(result.current.form.getField("email").touched).toBe(true);
  });
});

interface Deferred<T> {
  promise: Promise<T>;
  resolve: (value: T) => void;
}

function deferred<T>(): Deferred<T> {
  let resolve: (value: T) => void = () => undefined;
  const promise = new Promise<T>((done) => {
    resolve = done;
  });
  return { promise, resolve };
}

describe("asynchronous validation", () => {
  it("sets pending and validating, then clears them when the result succeeds", async () => {
    const runs: Deferred<readonly { path: string; code: string; message: string }[]>[] = [];
    const validate: ValidateField<unknown> = () => {
      const next = deferred<readonly { path: string; code: string; message: string }[]>();
      runs.push(next);
      return next.promise;
    };
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "ada@example.com" },
      mode: "change",
      fields: { email: { validate } }
    }));

    act(() => result.current.setValue("email", "a"));
    expect(result.current.getField("email").pending).toBe(true);
    expect(result.current.validating).toBe(true);

    await act(async () => {
      runs[0]?.resolve([]);
      await runs[0]?.promise;
    });

    expect(result.current.getField("email").pending).toBe(false);
    expect(result.current.validating).toBe(false);
    expect(result.current.issues).toEqual({});
  });

  it("replaces issues, keeps several issues, and clears them with an empty result", async () => {
    const runs: Deferred<readonly ReturnType<typeof issue>[]>[] = [];
    const validate: ValidateField<unknown> = () => {
      const next = deferred<readonly ReturnType<typeof issue>[]>();
      runs.push(next);
      return next.promise;
    };
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "" },
      mode: "change",
      fields: { email: { validate } }
    }));

    act(() => result.current.setValue("email", "a"));
    await act(async () => {
      runs[0]?.resolve([
        issue("email", "required", "Email is required."),
        issue("email", "format", "Email is not valid.")
      ]);
      await runs[0]?.promise;
    });
    expect(result.current.issues.email).toEqual([
      issue("email", "required", "Email is required."),
      issue("email", "format", "Email is not valid.")
    ]);

    act(() => result.current.setValue("email", "b"));
    await act(async () => {
      runs[1]?.resolve([issue("email", "format", "Still invalid.")]);
      await runs[1]?.promise;
    });
    expect(result.current.issues.email).toEqual([issue("email", "format", "Still invalid.")]);

    act(() => result.current.setValue("email", "ada@example.com"));
    await act(async () => {
      runs[2]?.resolve([]);
      await runs[2]?.promise;
    });
    expect(result.current.issues).toEqual({});
    expect(result.current.getField("email").pending).toBe(false);
    expect(result.current.validating).toBe(false);
  });

  it("keeps the newer result when an older run finishes later", async () => {
    const runs: Deferred<readonly ReturnType<typeof issue>[]>[] = [];
    const signals: AbortSignal[] = [];
    const validate: ValidateField<unknown> = (_value, context) => {
      if (context.signal) signals.push(context.signal);
      const next = deferred<readonly ReturnType<typeof issue>[]>();
      runs.push(next);
      return next.promise;
    };
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "" },
      mode: "change",
      fields: { email: { validate } }
    }));

    act(() => result.current.setValue("email", "a"));
    act(() => result.current.setValue("email", "b"));
    expect(signals[0]?.aborted).toBe(true);
    expect(result.current.getField("email").pending).toBe(true);

    await act(async () => {
      runs[1]?.resolve([issue("email", "format", "B is invalid.")]);
      await runs[1]?.promise;
    });
    expect(result.current.issues.email).toEqual([issue("email", "format", "B is invalid.")]);
    expect(result.current.getField("email").pending).toBe(false);

    await act(async () => {
      runs[0]?.resolve([]);
      await runs[0]?.promise;
    });
    expect(result.current.issues.email).toEqual([issue("email", "format", "B is invalid.")]);
    expect(result.current.getField("email").pending).toBe(false);
  });

  it("does not let an older run clear pending for a newer run", async () => {
    const runs: Deferred<readonly ReturnType<typeof issue>[]>[] = [];
    const validate: ValidateField<unknown> = () => {
      const next = deferred<readonly ReturnType<typeof issue>[]>();
      runs.push(next);
      return next.promise;
    };
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "" },
      mode: "change",
      fields: { email: { validate } }
    }));

    act(() => result.current.setValue("email", "a"));
    act(() => result.current.setValue("email", "b"));
    await act(async () => {
      runs[0]?.resolve([]);
      await runs[0]?.promise;
    });

    expect(result.current.getField("email").pending).toBe(true);
    expect(result.current.validating).toBe(true);
    expect(result.current.issues).toEqual({});

    await act(async () => {
      runs[1]?.resolve([issue("email", "format", "B is invalid.")]);
      await runs[1]?.promise;
    });
    expect(result.current.getField("email").pending).toBe(false);
    expect(result.current.issues.email).toEqual([issue("email", "format", "B is invalid.")]);
  });

  it("lets a synchronous result replace an older asynchronous run", async () => {
    const runs: Deferred<readonly ReturnType<typeof issue>[]>[] = [];
    const signals: AbortSignal[] = [];
    const validate: ValidateField<unknown> = (value, context) => {
      if (context.signal) signals.push(context.signal);
      if (value === "sync") return [issue("email", "sync", "Sync issue.")];
      const next = deferred<readonly ReturnType<typeof issue>[]>();
      runs.push(next);
      return next.promise;
    };
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "" },
      mode: "change",
      fields: { email: { validate } }
    }));

    act(() => result.current.setValue("email", "async"));
    expect(result.current.getField("email").pending).toBe(true);
    act(() => result.current.setValue("email", "sync"));
    expect(signals[0]?.aborted).toBe(true);
    expect(result.current.getField("email").pending).toBe(false);
    expect(result.current.validating).toBe(false);
    expect(result.current.issues.email).toEqual([issue("email", "sync", "Sync issue.")]);

    await act(async () => {
      runs[0]?.resolve([]);
      await runs[0]?.promise;
    });
    expect(result.current.issues.email).toEqual([issue("email", "sync", "Sync issue.")]);
    expect(result.current.getField("email").pending).toBe(false);
    expect(result.current.validating).toBe(false);
  });

  it("drops an in-flight result after reset, including when the validator ignores abort", async () => {
    const runs: Deferred<readonly ReturnType<typeof issue>[]>[] = [];
    const signals: AbortSignal[] = [];
    const validate: ValidateField<unknown> = (_value, context) => {
      if (context.signal) signals.push(context.signal);
      const next = deferred<readonly ReturnType<typeof issue>[]>();
      runs.push(next);
      return next.promise;
    };
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "ada@example.com" },
      mode: "change",
      fields: { email: { validate } }
    }));

    act(() => result.current.setValue("email", "changed"));
    expect(result.current.validating).toBe(true);
    act(() => result.current.reset());
    expect(signals[0]?.aborted).toBe(true);
    expect(result.current.values.email).toBe("ada@example.com");
    expect(result.current.getField("email").pending).toBe(false);
    expect(result.current.validating).toBe(false);

    await act(async () => {
      runs[0]?.resolve([issue("email", "format", "Late error.")]);
      await runs[0]?.promise;
    });
    expect(result.current.issues).toEqual({});
    expect(result.current.values.email).toBe("ada@example.com");
    expect(result.current.getField("email").pending).toBe(false);
    expect(result.current.validating).toBe(false);
  });

  it("does not apply a late result to a field that was unregistered", async () => {
    const runs: Deferred<readonly ReturnType<typeof issue>[]>[] = [];
    const validate: ValidateField<unknown> = () => {
      const next = deferred<readonly ReturnType<typeof issue>[]>();
      runs.push(next);
      return next.promise;
    };
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "" },
      mode: "change",
      fields: { email: { validate } }
    }));

    act(() => result.current.setValue("email", "a"));
    act(() => result.current.unregister("email"));
    expect(result.current.getField("email").pending).toBe(false);

    await act(async () => {
      runs[0]?.resolve([issue("email", "format", "Late error.")]);
      await runs[0]?.promise;
    });
    expect(result.current.issues).toEqual({});
    expect(result.current.validating).toBe(false);
  });

  it("aborts outstanding validation on unmount and ignores its result", async () => {
    const runs: Deferred<readonly ReturnType<typeof issue>[]>[] = [];
    const signals: AbortSignal[] = [];
    const validate: ValidateField<unknown> = (_value, context) => {
      if (context.signal) signals.push(context.signal);
      const next = deferred<readonly ReturnType<typeof issue>[]>();
      runs.push(next);
      return next.promise;
    };
    const { result, unmount } = renderHook(() => useFormState({
      initialValues: { email: "" },
      mode: "change",
      fields: { email: { validate } }
    }));

    act(() => result.current.setValue("email", "a"));
    unmount();
    expect(signals[0]?.aborted).toBe(true);

    await act(async () => {
      runs[0]?.resolve([issue("email", "format", "Late error.")]);
      await runs[0]?.promise;
    });
    expect(result.current.issues).toEqual({});
  });

  it("stays validating until every current field run finishes", async () => {
    const emailRuns: Deferred<readonly ReturnType<typeof issue>[]>[] = [];
    const nameRuns: Deferred<readonly ReturnType<typeof issue>[]>[] = [];
    const emailValidate: ValidateField<unknown> = () => {
      const next = deferred<readonly ReturnType<typeof issue>[]>();
      emailRuns.push(next);
      return next.promise;
    };
    const nameValidate: ValidateField<unknown> = () => {
      const next = deferred<readonly ReturnType<typeof issue>[]>();
      nameRuns.push(next);
      return next.promise;
    };
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "", name: "" },
      mode: "change",
      fields: { email: { validate: emailValidate }, name: { validate: nameValidate } }
    }));

    act(() => {
      result.current.setValue("email", "a");
      result.current.setValue("name", "b");
    });
    expect(result.current.getField("email").pending).toBe(true);
    expect(result.current.getField("name").pending).toBe(true);
    expect(result.current.validating).toBe(true);

    await act(async () => {
      emailRuns[0]?.resolve([]);
      await emailRuns[0]?.promise;
    });
    expect(result.current.getField("email").pending).toBe(false);
    expect(result.current.getField("name").pending).toBe(true);
    expect(result.current.validating).toBe(true);

    await act(async () => {
      nameRuns[0]?.resolve([issue("name", "required", "Name is required.")]);
      await nameRuns[0]?.promise;
    });
    expect(result.current.validating).toBe(false);
    expect(result.current.issues.name).toEqual([issue("name", "required", "Name is required.")]);
    expect(result.current.issues.email).toBeUndefined();
  });

  it("waits for asynchronous validation before submit and blocks when issues remain", async () => {
    const runs: Deferred<readonly ReturnType<typeof issue>[]>[] = [];
    const onSubmit = vi.fn();
    const validate: ValidateField<unknown> = () => {
      const next = deferred<readonly ReturnType<typeof issue>[]>();
      runs.push(next);
      return next.promise;
    };
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "" },
      fields: { email: { validate } },
      onSubmit
    }));

    let accepted = true;
    let submission: Promise<boolean> = Promise.resolve(true);
    act(() => {
      submission = result.current.submit();
    });
    expect(onSubmit).not.toHaveBeenCalled();
    expect(result.current.getField("email").pending).toBe(true);
    expect(result.current.validating).toBe(true);
    expect(result.current.submitting).toBe(false);

    await act(async () => {
      runs[0]?.resolve([issue("email", "required", "Email is required.")]);
      accepted = await submission;
    });
    expect(accepted).toBe(false);
    expect(onSubmit).not.toHaveBeenCalled();
    expect(result.current.submitted).toBe(false);
    expect(result.current.submitting).toBe(false);
    expect(result.current.issues.email).toEqual([issue("email", "required", "Email is required.")]);
  });

  it("submits after the current asynchronous validation succeeds", async () => {
    const runs: Deferred<readonly ReturnType<typeof issue>[]>[] = [];
    const onSubmit = vi.fn();
    const validate: ValidateField<unknown> = () => {
      const next = deferred<readonly ReturnType<typeof issue>[]>();
      runs.push(next);
      return next.promise;
    };
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "ada@example.com" },
      fields: { email: { validate } },
      onSubmit
    }));

    let accepted = false;
    let submission: Promise<boolean> = Promise.resolve(false);
    act(() => {
      submission = result.current.submit();
    });
    expect(onSubmit).not.toHaveBeenCalled();

    await act(async () => {
      runs[0]?.resolve([]);
      accepted = await submission;
    });
    expect(accepted).toBe(true);
    expect(onSubmit).toHaveBeenCalledOnce();
    expect(result.current.submitted).toBe(true);
    expect(result.current.validating).toBe(false);
  });

  it("does not submit a stale or reset validation result", async () => {
    const runs: Deferred<readonly ReturnType<typeof issue>[]>[] = [];
    const onSubmit = vi.fn();
    const validate: ValidateField<unknown> = () => {
      const next = deferred<readonly ReturnType<typeof issue>[]>();
      runs.push(next);
      return next.promise;
    };
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "ada@example.com" },
      mode: "change",
      fields: { email: { validate } },
      onSubmit
    }));

    let accepted = true;
    let submission: Promise<boolean> = Promise.resolve(true);
    act(() => {
      submission = result.current.submit();
    });
    act(() => result.current.setValue("email", "next"));
    await act(async () => {
      runs[1]?.resolve([issue("email", "format", "Fresh field issue.")]);
      runs[0]?.resolve([]);
      accepted = await submission;
    });
    expect(accepted).toBe(false);
    expect(onSubmit).not.toHaveBeenCalled();
    expect(result.current.issues.email).toEqual([issue("email", "format", "Fresh field issue.")]);

    act(() => {
      submission = result.current.submit();
    });
    act(() => result.current.reset());
    await act(async () => {
      runs[2]?.resolve([issue("email", "format", "Reset should drop this.")]);
      accepted = await submission;
    });
    expect(accepted).toBe(false);
    expect(onSubmit).not.toHaveBeenCalled();
    expect(result.current.issues).toEqual({});
    expect(result.current.values.email).toBe("ada@example.com");
    expect(result.current.getField("email").pending).toBe(false);
    expect(result.current.validating).toBe(false);
  });

  it("keeps a newer field result when a form result finishes later", async () => {
    const fieldRuns: Deferred<readonly ReturnType<typeof issue>[]>[] = [];
    const formRuns: Deferred<readonly ReturnType<typeof issue>[]>[] = [];
    const validateField: ValidateField<unknown> = () => {
      const next = deferred<readonly ReturnType<typeof issue>[]>();
      fieldRuns.push(next);
      return next.promise;
    };
    const validateForm: ValidateForm<{ email: string }> = () => {
      const next = deferred<readonly ReturnType<typeof issue>[]>();
      formRuns.push(next);
      return next.promise;
    };
    const onSubmit = vi.fn();
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "ada@example.com" },
      mode: "change",
      fields: { email: { validate: validateField } },
      validate: validateForm,
      onSubmit
    }));

    let submission: Promise<boolean> = Promise.resolve(true);
    act(() => {
      submission = result.current.submit();
    });
    act(() => result.current.setValue("email", "next"));
    await act(async () => {
      formRuns[0]?.resolve([issue("email", "stale", "Stale form issue.")]);
      fieldRuns[0]?.resolve([issue("email", "old", "Old field issue.")]);
      fieldRuns[1]?.resolve([issue("email", "fresh", "Fresh field issue.")]);
      await submission;
    });

    expect(onSubmit).not.toHaveBeenCalled();
    expect(result.current.issues.email).toEqual([issue("email", "fresh", "Fresh field issue.")]);
  });

  it("merges current field and form issues without repeating the same issue", async () => {
    const fieldRuns: Deferred<readonly ReturnType<typeof issue>[]>[] = [];
    const formRuns: Deferred<readonly ReturnType<typeof issue>[]>[] = [];
    const validateField: ValidateField<unknown> = () => {
      const next = deferred<readonly ReturnType<typeof issue>[]>();
      fieldRuns.push(next);
      return next.promise;
    };
    const validateForm: ValidateForm<{ email: string }> = () => {
      const next = deferred<readonly ReturnType<typeof issue>[]>();
      formRuns.push(next);
      return next.promise;
    };
    const { result } = renderHook(() => useFormState({
      initialValues: { email: "" },
      fields: { email: { validate: validateField } },
      validate: validateForm
    }));

    let accepted = true;
    await act(async () => {
      const submission = result.current.submit();
      fieldRuns[0]?.resolve([issue("email", "required", "Email is required.")]);
      formRuns[0]?.resolve([
        issue("email", "required", "Email is required."),
        issue("email", "domain", "Use the company domain.")
      ]);
      accepted = await submission;
    });

    expect(accepted).toBe(false);
    expect(result.current.issues.email).toEqual([
      issue("email", "required", "Email is required."),
      issue("email", "domain", "Use the company domain.")
    ]);
  });
});
