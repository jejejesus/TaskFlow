import { beforeEach, describe, expect, it, vi } from "vitest";
import { ApiError } from "@/lib/api/helper";

const mocks = vi.hoisted(() => ({ fetch: vi.fn(), revalidate: vi.fn() }));
vi.mock("@/lib/api/server", () => ({ serverApiFetch: mocks.fetch }));
vi.mock("next/cache", () => ({ revalidatePath: mocks.revalidate }));
import {
  deleteNotificationAction,
  markAllNotificationsReadAction,
  markNotificationReadAction,
  updateNotificationPreferencesAction,
} from "./notification-actions";

const id = "f711199a-567b-4567-9abc-0123456789ab";

beforeEach(() => {
  mocks.fetch.mockReset();
  mocks.revalidate.mockReset();
});

describe("notification actions", () => {
  it("rejects invalid identifiers before calling the API", async () => {
    for (const invalid of ["bad-id", "", null, 123]) {
      expect(await markNotificationReadAction(invalid as string)).toMatchObject({
        success: false,
      });
      expect(await deleteNotificationAction(invalid as string)).toMatchObject({ success: false });
    }
    expect(mocks.fetch).not.toHaveBeenCalled();
    expect(mocks.revalidate).not.toHaveBeenCalled();
  });

  it("marks one notification as read and revalidates notification routes", async () => {
    mocks.fetch.mockResolvedValue(undefined);

    expect(await markNotificationReadAction(id)).toEqual({ success: true, data: null });
    expect(mocks.fetch).toHaveBeenCalledExactlyOnceWith(`/notifications/${id}/read`, {
      method: "POST",
    });
    expect(mocks.revalidate.mock.calls).toEqual([
      ["/notifications", "page"],
      ["/settings/notifications", "page"],
    ]);
  });

  it("marks every notification as read", async () => {
    mocks.fetch.mockResolvedValue(undefined);

    expect(await markAllNotificationsReadAction()).toEqual({ success: true, data: null });
    expect(mocks.fetch).toHaveBeenCalledExactlyOnceWith("/notifications/read-all", {
      method: "POST",
    });
  });

  it("deletes a notification", async () => {
    mocks.fetch.mockResolvedValue(undefined);

    expect(await deleteNotificationAction(id)).toEqual({ success: true, data: null });
    expect(mocks.fetch).toHaveBeenCalledExactlyOnceWith(`/notifications/${id}`, {
      method: "DELETE",
    });
  });

  it("validates and updates notification preferences", async () => {
    const preferences = {
      userId: id,
      emailEnabled: true,
      emailForMentions: false,
      emailForInvitations: true,
      emailForTeamActivity: false,
      updatedAt: "2026-01-01T00:00:00Z",
    };
    mocks.fetch.mockResolvedValue(preferences);

    expect(
      await updateNotificationPreferencesAction({
        emailEnabled: true,
        emailForMentions: false,
        emailForInvitations: true,
        emailForTeamActivity: false,
      }),
    ).toEqual({ success: true, data: preferences });
    expect(mocks.fetch).toHaveBeenCalledWith("/notifications/preferences", {
      method: "PUT",
      body: JSON.stringify({
        emailEnabled: true,
        emailForMentions: false,
        emailForInvitations: true,
        emailForTeamActivity: false,
      }),
    });
  });

  it("rejects malformed preferences without calling the API", async () => {
    expect(
      await updateNotificationPreferencesAction({
        emailEnabled: "yes",
      } as never),
    ).toMatchObject({ success: false });
    expect(mocks.fetch).not.toHaveBeenCalled();
  });

  it("propagates API errors without revalidating", async () => {
    mocks.fetch.mockRejectedValue(new ApiError(401, "Sesión expirada"));

    expect(await markAllNotificationsReadAction()).toEqual({
      success: false,
      status: 401,
      error: "Sesión expirada",
    });
    expect(mocks.revalidate).not.toHaveBeenCalled();
  });
});
