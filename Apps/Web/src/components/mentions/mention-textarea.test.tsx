// @vitest-environment jsdom
import "@testing-library/jest-dom/vitest";
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest";
import { useState } from "react";
import { cleanup, fireEvent, render, screen, waitFor } from "@testing-library/react";

const mocks = vi.hoisted(() => ({ search: vi.fn() }));
vi.mock("@/actions/mention-actions", () => ({ searchMentionsAction: mocks.search }));
import { MentionTextarea } from "./mention-textarea";

const teamId = "f711199a-567b-4567-9abc-0123456789ab";
const suggestion = {
  userId: "a711199a-567b-4567-9abc-0123456789ab",
  fullName: "Juan Pérez",
  email: "juan@example.com",
  profilePhotoUrl: null,
  mentionHandle: "juan",
};

function Harness({
  teamId,
  onChange,
}: {
  teamId: string | null;
  onChange: (value: string) => void;
}) {
  const [value, setValue] = useState("");
  return (
    <MentionTextarea
      value={value}
      onChange={(next) => {
        setValue(next);
        onChange(next);
      }}
      teamId={teamId}
    />
  );
}

beforeEach(() => {
  mocks.search.mockReset();
});
afterEach(() => cleanup());

describe("mention textarea", () => {
  it("suggests team members after typing @ and inserts the handle", async () => {
    mocks.search.mockResolvedValue({ success: true, data: [suggestion] });
    const onChange = vi.fn();

    render(<Harness onChange={onChange} teamId={teamId} />);
    const textarea = screen.getByRole("textbox");
    fireEvent.change(textarea, { target: { value: "Hola @ju" } });

    await waitFor(() => expect(mocks.search).toHaveBeenCalledWith(teamId, "ju"));
    const option = await screen.findByRole("option", { name: /Juan Pérez/ });
    fireEvent.click(option);

    expect(onChange).toHaveBeenLastCalledWith("Hola @juan ");
  });

  it("does not search when the task has no team", async () => {
    const onChange = vi.fn();

    render(<Harness onChange={onChange} teamId={null} />);
    fireEvent.change(screen.getByRole("textbox"), { target: { value: "@ju" } });

    await new Promise((resolve) => window.setTimeout(resolve, 250));
    expect(mocks.search).not.toHaveBeenCalled();
    expect(screen.queryByRole("listbox")).not.toBeInTheDocument();
  });
});
