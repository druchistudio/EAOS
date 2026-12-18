import { useState } from "react";
import { fireEvent, render, screen } from "@testing-library/react";
import userEvent from "@testing-library/user-event";
import { describe, expect, it } from "vitest";
import { ThemeProvider } from "@eaos/ui";
import type { TokenInputValue } from "@eaos/design-tokens";
import {
  DatePicker,
  DateRangePicker,
  ErrorMessage,
  FormField,
  TimePicker,
  useFormState,
  type DatePickerProps,
  type DateRangeValue,
  type TimePickerProps
} from "@eaos/ui";

type DateValueIsString = NonNullable<DatePickerProps["value"]> extends string ? true : false;
type TimeValueIsString = NonNullable<TimePickerProps["value"]> extends string ? true : false;
type DateObjectRejected = Date extends NonNullable<DatePickerProps["value"]> ? false : true;
type RangeStartIsString = DateRangeValue["start"] extends string ? true : false;
const dateValueIsString: DateValueIsString = true;
const timeValueIsString: TimeValueIsString = true;
const dateObjectRejected: DateObjectRejected = true;
const rangeStartIsString: RangeStartIsString = true;
void dateValueIsString;
void timeValueIsString;
void dateObjectRejected;
void rangeStartIsString;

const color = (value: string): TokenInputValue => ({ kind: "color", value });

function changeValue(input: HTMLElement, value: string) {
  fireEvent.change(input, { target: { value } });
}

describe("DatePicker", () => {
  it("keeps a date-only string and native constraints", () => {
    const seen: string[] = [];
    function Day() {
      const [value, setValue] = useState("");
      return (
        <DatePicker
          aria-label="Start"
          className="caller-date"
          min="2026-01-01"
          max="2026-12-31"
          required
          value={value}
          onValueChange={(next) => {
            seen.push(next);
            setValue(next);
          }}
        />
      );
    }
    render(<Day />);
    const input = screen.getByLabelText("Start") as HTMLInputElement;
    expect(input.type).toBe("date");
    expect(input.value).toBe("");
    expect(input.required).toBe(true);
    expect(input.getAttribute("min")).toBe("2026-01-01");
    expect(input.getAttribute("max")).toBe("2026-12-31");
    expect(input.className).toContain("caller-date");
    expect(input.className).toContain("border-solid");
    changeValue(input, "2026-06-15");
    expect(seen).toEqual(["2026-06-15"]);
    expect(input.value).toBe("2026-06-15");
    expect(input.value).not.toContain("T");
    expect(input.value).not.toContain("Z");
  });

  it("marks invalid state, merges descriptions, and binds the string", () => {
    function Day() {
      const form = useFormState({ initialValues: { day: "" } });
      return (
        <>
          <label htmlFor="day">Day</label>
          <DatePicker
            id="day"
            binding={form.register("day")}
            invalid
            pending
            describedBy="day-error"
            aria-describedby="extra"
          />
          <p>Value {String(form.getField("day").value)}</p>
          <p>Touched {String(form.getField("day").touched)}</p>
        </>
      );
    }
    render(<Day />);
    const input = screen.getByLabelText("Day") as HTMLInputElement;
    expect(input.getAttribute("aria-invalid")).toBe("true");
    expect(input.getAttribute("aria-describedby")).toBe("day-error extra");
    expect(input.getAttribute("data-pending")).toBe("true");
    expect(input.getAttribute("aria-busy")).toBe("true");
    changeValue(input, "2026-06-15");
    expect(screen.getByText("Value 2026-06-15")).toBeTruthy();
    fireEvent.blur(input);
    expect(screen.getByText("Touched true")).toBeTruthy();
  });

  it("does not coerce a non-string binding and can be disabled", () => {
    function Day() {
      const form = useFormState({ initialValues: { day: 20260615 } });
      return <DatePicker aria-label="Locked day" binding={form.register("day")} disabled />;
    }
    render(<Day />);
    const input = screen.getByLabelText("Locked day") as HTMLInputElement;
    expect(input.value).toBe("");
    expect(input.disabled).toBe(true);
  });
});

describe("TimePicker", () => {
  it("keeps a time-only string, step, and native constraints", () => {
    const seen: string[] = [];
    function Clock() {
      const [value, setValue] = useState("");
      return (
        <TimePicker
          aria-label="Opens"
          className="caller-time"
          min="09:00"
          max="17:00"
          required
          value={value}
          onValueChange={(next) => {
            seen.push(next);
            setValue(next);
          }}
        />
      );
    }
    const view = render(<Clock />);
    const input = screen.getByLabelText("Opens") as HTMLInputElement;
    expect(input.type).toBe("time");
    expect(input.value).toBe("");
    expect(input.required).toBe(true);
    expect(input.getAttribute("min")).toBe("09:00");
    expect(input.getAttribute("max")).toBe("17:00");
    expect(input.getAttribute("step")).toBe("60");
    expect(input.className).toContain("caller-time");
    changeValue(input, "09:30");
    expect(seen).toEqual(["09:30"]);
    expect(input.value).toBe("09:30");
    expect(input.value).not.toContain("T");
    expect(input.value).not.toContain("Z");
    view.rerender(
      <TimePicker aria-label="Opens" step={1} value="09:30:15" onValueChange={() => undefined} />
    );
    const precise = screen.getByLabelText("Opens") as HTMLInputElement;
    expect(precise.getAttribute("step")).toBe("1");
    expect(precise.value).toBe("09:30:15");
  });

  it("marks invalid state and binds the string", () => {
    function Clock() {
      const form = useFormState({ initialValues: { opens: "" } });
      return (
        <>
          <label htmlFor="opens">Opens</label>
          <TimePicker id="opens" binding={form.register("opens")} invalid describedBy="opens-error" aria-describedby="extra" />
          <p>Value {String(form.getField("opens").value)}</p>
          <p>Touched {String(form.getField("opens").touched)}</p>
        </>
      );
    }
    render(<Clock />);
    const input = screen.getByLabelText("Opens") as HTMLInputElement;
    expect(input.getAttribute("aria-invalid")).toBe("true");
    expect(input.getAttribute("aria-describedby")).toBe("opens-error extra");
    changeValue(input, "09:30");
    expect(screen.getByText("Value 09:30")).toBeTruthy();
    fireEvent.blur(input);
    expect(screen.getByText("Touched true")).toBeTruthy();
  });

  it("does not coerce a non-string binding and can be disabled", () => {
    function Clock() {
      const form = useFormState({ initialValues: { opens: 930 } });
      return <TimePicker aria-label="Locked time" binding={form.register("opens")} disabled />;
    }
    render(<Clock />);
    const input = screen.getByLabelText("Locked time") as HTMLInputElement;
    expect(input.value).toBe("");
    expect(input.disabled).toBe(true);
  });
});

describe("DateRangePicker", () => {
  it("reports the complete range and keeps a reversed range in entered order", () => {
    const seen: DateRangeValue[] = [];
    function Stay() {
      const [value, setValue] = useState<DateRangeValue>({ start: "", end: "" });
      return (
        <DateRangePicker
          id="stay"
          name="stay"
          className="caller-range"
          startLabel="Start"
          endLabel="End"
          min="2026-01-01"
          max="2026-12-31"
          pending
          value={value}
          onValueChange={(next) => {
            seen.push(next);
            setValue(next);
          }}
        />
      );
    }
    render(<Stay />);
    const start = screen.getByLabelText("Start") as HTMLInputElement;
    const end = screen.getByLabelText("End") as HTMLInputElement;
    expect(start.value).toBe("");
    expect(end.value).toBe("");
    expect(start.getAttribute("min")).toBe("2026-01-01");
    expect(end.getAttribute("max")).toBe("2026-12-31");
    expect(start.getAttribute("name")).toBe("stay-start");
    expect(end.getAttribute("name")).toBe("stay-end");
    expect(document.getElementById("stay")?.className).toContain("caller-range");
    changeValue(start, "2026-12-02");
    expect(seen.at(-1)).toEqual({ start: "2026-12-02", end: "" });
    expect(start.getAttribute("aria-invalid")).toBeNull();
    changeValue(end, "2026-12-01");
    expect(seen.at(-1)).toEqual({ start: "2026-12-02", end: "2026-12-01" });
    expect(start.value).toBe("2026-12-02");
    expect(end.value).toBe("2026-12-01");
    expect(start.getAttribute("aria-invalid")).toBe("true");
    expect(end.getAttribute("aria-invalid")).toBe("true");
    expect(start.getAttribute("data-pending")).toBe("true");
    expect(document.getElementById("stay")?.getAttribute("aria-busy")).toBe("true");
  });

  it("associates both inputs with an error and a form field", () => {
    render(
      <FormField id="travel" label="Travel" description="Inclusive dates" error="Start must be on or before the end.">
        <DateRangePicker
          startLabel="Departure"
          endLabel="Return"
          describedBy="caller-note"
          aria-describedby="extra"
          value={{ start: "2026-12-02", end: "2026-12-01" }}
          onValueChange={() => undefined}
        />
      </FormField>
    );
    const departure = screen.getByLabelText("Departure");
    const returning = screen.getByLabelText("Return");
    expect(departure.getAttribute("aria-describedby")).toBe("caller-note travel-description travel-error extra");
    expect(returning.getAttribute("aria-describedby")).toBe("caller-note travel-description travel-error extra");
    expect(document.getElementById("travel-error")?.textContent).toContain("Start must be on or before the end.");
    expect((departure as HTMLInputElement).value).toBe("2026-12-02");
    expect((returning as HTMLInputElement).value).toBe("2026-12-01");
  });

  it("supports required, disabled, keyboard focus, and a range binding", async () => {
    const user = userEvent.setup();
    function Stay() {
      const form = useFormState({
        initialValues: { stay: { start: "2026-01-01", end: "2026-01-03" } }
      });
      const stay = form.getField("stay").value as DateRangeValue;
      return (
        <>
          <DateRangePicker startLabel="Arrival" endLabel="Departure" binding={form.register("stay")} required />
          <ErrorMessage id="stay-error" errors="Choose a valid stay." />
          <p>Range {stay.start}/{stay.end}</p>
          <p>Touched {String(form.getField("stay").touched)}</p>
        </>
      );
    }
    const view = render(<Stay />);
    const arrival = screen.getByLabelText(/Arrival/) as HTMLInputElement;
    const departure = screen.getByLabelText(/Departure/) as HTMLInputElement;
    expect(arrival.value).toBe("2026-01-01");
    expect(departure.value).toBe("2026-01-03");
    expect(arrival.required).toBe(true);
    expect(departure.required).toBe(true);
    await user.tab();
    expect(document.activeElement).toBe(arrival);
    await user.tab();
    expect(document.activeElement).toBe(departure);
    changeValue(departure, "2026-01-04");
    expect(screen.getByText("Range 2026-01-01/2026-01-04")).toBeTruthy();
    fireEvent.blur(departure);
    expect(screen.getByText("Touched true")).toBeTruthy();

    view.rerender(
      <DateRangePicker startLabel="Arrival" endLabel="Departure" value={{ start: "", end: "" }} disabled onValueChange={() => undefined} />
    );
    expect((screen.getByLabelText("Arrival") as HTMLInputElement).disabled).toBe(true);
    expect((screen.getByLabelText("Departure") as HTMLInputElement).disabled).toBe(true);
  });

  it("does not treat a non-range binding as dates", () => {
    function Stay() {
      const form = useFormState({ initialValues: { stay: "2026-01-01" } });
      return <DateRangePicker startLabel="Arrival" endLabel="Departure" binding={form.register("stay")} />;
    }
    render(<Stay />);
    expect((screen.getByLabelText("Arrival") as HTMLInputElement).value).toBe("");
    expect((screen.getByLabelText("Departure") as HTMLInputElement).value).toBe("");
  });
});

describe("date and time themes", () => {
  it("renders the same date input in separate admin and cms themes", () => {
    const overrides = {
      admin: {
        "color.primary": color("#2563eb"),
        "color.accent": color("#14b8a6"),
        "color.background": color("#f5f7fb"),
        "color.surface": color("#ffffff"),
        "color.focus": color("#2563eb")
      },
      cms: {
        "color.primary": color("#7c3aed"),
        "color.accent": color("#c2410c"),
        "color.background": color("#fdf4ff"),
        "color.surface": color("#fff7ed"),
        "color.focus": color("#7c3aed")
      }
    };
    render(
      <>
        <ThemeProvider context="admin" contextOverrides={overrides.admin}>
          <DatePicker aria-label="Admin day" value="2026-06-15" onValueChange={() => undefined} />
        </ThemeProvider>
        <ThemeProvider context="cms" contextOverrides={overrides.cms}>
          <DatePicker aria-label="CMS day" value="2026-06-16" onValueChange={() => undefined} />
        </ThemeProvider>
      </>
    );
    const admin = document.querySelector('[data-theme="admin"]');
    const cms = document.querySelector('[data-theme="cms"]');
    expect(admin).not.toBe(cms);
    expect((admin?.querySelector("input") as HTMLInputElement | null)?.value).toBe("2026-06-15");
    expect(admin?.querySelector("input")?.className).toContain("border-solid");
    expect(cms?.querySelector("input")?.className).toContain("focus-visible:border-[var(--color-focus");
    expect(cms?.querySelector("input")?.className).not.toContain("focus-visible:ring-2");
  });
});
