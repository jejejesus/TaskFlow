import { beforeEach, describe, expect, it, vi } from "vitest";
import { ApiError } from "@/lib/api/helper";

const mocks = vi.hoisted(() => ({ fetch: vi.fn() }));
vi.mock("@/lib/api/server", () => ({ serverApiFetch: mocks.fetch }));
import { searchMentionsAction } from "./mention-actions";

const teamId = "f711199a-567b-4567-9abc-0123456789ab";

beforeEach(() => {
  mocks.fetch.mockReset();
});

describe("mention search action", () => {
  it("rejects invalid teams before calling the API", async () => {
    for (const invalid of ["bad-id", "", null, 123]) {
      expect(await searchMentionsAction(invalid as string, "juan")).toMatchObject({
        success: false,
      });
    }
    expect(mocks.fetch).not.toHaveBeenCalled();
  });

  it("encodes the team identifier and optional query", async () => {
    const suggestions = [
      {
        userId: teamId,
        fullName: "Juan Pérez",
        email: "juan@example.com",
        profilePhotoUrl: null,
        mentionHandle: "juan",
      },
    ];
    mocks.fetch.mockResolvedValue(suggestions);

    expect(await searchMentionsAction(teamId, " juan ")).toEqual({
      success: true,
      data: suggestions,
    });
    expect(mocks.fetch).toHaveBeenCalledExactlyOnceWith(
      `/teams/${teamId}/mentions/search?query=juan`,
    );

    mocks.fetch.mockClear();
    await searchMentionsAction(teamId, "");
    expect(mocks.fetch).toHaveBeenCalledExactlyOnceWith(`/teams/${teamId}/mentions/search`);
  });

  it("propagates API errors", async () => {
    mocks.fetch.mockRejectedValue(new ApiError(403, "Sin acceso"));

    expect(await searchMentionsAction(teamId, "juan")).toEqual({
      success: false,
      status: 403,
      error: "Sin acceso",
    });
  });
});
