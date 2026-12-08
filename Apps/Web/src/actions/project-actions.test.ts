import { beforeEach, describe, expect, it, vi } from "vitest";
import { ApiError } from "@/lib/api/helper";
import { ProjectStatus, ProjectVersionStatus } from "@/lib/api/projects";

const mocks = vi.hoisted(() => ({ fetch: vi.fn(), revalidate: vi.fn() }));
vi.mock("@/lib/api/server", () => ({ serverApiFetch: mocks.fetch }));
vi.mock("next/cache", () => ({ revalidatePath: mocks.revalidate }));
import {
  archiveVersionAction,
  assignProjectLeadAction,
  changeProjectStatusAction,
  deleteComponentAction,
  deleteVersionAction,
  releaseVersionAction,
  saveComponentAction,
  saveVersionAction,
  updateProjectSettingsAction,
} from "./project-actions";

const id = "f711199a-567b-4567-9abc-0123456789ab";
const otherId = "f711199a-567b-4567-9abc-0123456789ac";

beforeEach(() => {
  mocks.fetch.mockReset();
  mocks.revalidate.mockReset();
});

const revalidatedPaths = [
  "/",
  "/projects",
  "/projects/[projectSlug]",
  "/projects/[projectSlug]/settings",
  "/teams",
  "/teams/[teamSlug]",
];

describe("project management actions", () => {
  it("rejects invalid identifiers and enums without calling the API", async () => {
    expect(await changeProjectStatusAction("bad", ProjectStatus.Archived)).toMatchObject({
      success: false,
    });
    expect(await changeProjectStatusAction(id, ProjectStatus.Deleted)).toMatchObject({
      success: false,
    });
    expect(await assignProjectLeadAction(id, "bad")).toMatchObject({ success: false });
    expect(
      await updateProjectSettingsAction(id, {
        enableBoard: "yes",
        enableSprints: false,
        enableComponents: false,
        enableVersions: false,
      } as never),
    ).toMatchObject({ success: false });
    expect(await deleteComponentAction(id, "bad")).toMatchObject({ success: false });
    expect(await deleteVersionAction(id, "bad")).toMatchObject({ success: false });
    expect(mocks.fetch).not.toHaveBeenCalled();
    expect(mocks.revalidate).not.toHaveBeenCalled();
  });

  it("changes the project status and revalidates project views", async () => {
    const response = { id, status: ProjectStatus.Archived };
    mocks.fetch.mockResolvedValue(response);

    expect(await changeProjectStatusAction(id, ProjectStatus.Archived)).toEqual({
      success: true,
      data: response,
    });
    expect(mocks.fetch).toHaveBeenCalledWith(`/projects/${id}/status`, {
      method: "PATCH",
      body: JSON.stringify({ status: ProjectStatus.Archived }),
    });
    expect(mocks.revalidate.mock.calls.map(([path]) => path)).toEqual(revalidatedPaths);
  });

  it("assigns a project lead and updates feature settings", async () => {
    mocks.fetch.mockResolvedValueOnce({ id, leadUserId: otherId });
    expect(await assignProjectLeadAction(id, otherId)).toMatchObject({ success: true });
    expect(mocks.fetch).toHaveBeenCalledWith(`/projects/${id}/lead`, {
      method: "PUT",
      body: JSON.stringify({ leadUserId: otherId }),
    });

    const settings = {
      enableBoard: true,
      enableSprints: false,
      enableComponents: true,
      enableVersions: true,
    };
    mocks.fetch.mockResolvedValueOnce(settings);
    expect(await updateProjectSettingsAction(id, settings)).toEqual({
      success: true,
      data: settings,
    });
    expect(mocks.fetch).toHaveBeenCalledWith(`/projects/${id}/settings`, {
      method: "PUT",
      body: JSON.stringify(settings),
    });
  });

  it("creates and updates components, trimming the name", async () => {
    mocks.fetch.mockResolvedValue({ id: otherId, name: "API" });
    expect(
      await saveComponentAction(id, null, {
        name: "  API  ",
        description: "Servicio",
        leadUserId: null,
      }),
    ).toMatchObject({ success: true });
    expect(mocks.fetch).toHaveBeenCalledWith(`/projects/${id}/components`, {
      method: "POST",
      body: JSON.stringify({ name: "API", description: "Servicio", leadUserId: null }),
    });

    mocks.fetch.mockClear();
    expect(
      await saveComponentAction(id, otherId, { name: "Web", description: null }),
    ).toMatchObject({ success: true });
    expect(mocks.fetch).toHaveBeenCalledWith(`/projects/${id}/components/${otherId}`, {
      method: "PUT",
      body: JSON.stringify({ name: "Web", description: null, leadUserId: null }),
    });
  });

  it("normalizes release dates and supports release and archive", async () => {
    mocks.fetch.mockResolvedValue({ id: otherId, status: ProjectVersionStatus.Unreleased });
    expect(
      await saveVersionAction(id, null, { name: "v1.0", releaseDate: "2026-02-01" }),
    ).toMatchObject({ success: true });
    expect(mocks.fetch).toHaveBeenCalledWith(`/projects/${id}/versions`, {
      method: "POST",
      body: JSON.stringify({
        name: "v1.0",
        description: undefined,
        releaseDate: new Date("2026-02-01").toISOString(),
      }),
    });

    mocks.fetch.mockClear();
    mocks.fetch.mockResolvedValue({ id: otherId, status: ProjectVersionStatus.Released });
    expect(await releaseVersionAction(id, otherId)).toMatchObject({ success: true });
    expect(mocks.fetch).toHaveBeenCalledWith(`/projects/${id}/versions/${otherId}/release`, {
      method: "POST",
      body: JSON.stringify({ releaseDate: null }),
    });

    mocks.fetch.mockClear();
    mocks.fetch.mockResolvedValue({ id: otherId, status: ProjectVersionStatus.Archived });
    expect(await archiveVersionAction(id, otherId)).toMatchObject({ success: true });
    expect(mocks.fetch).toHaveBeenCalledWith(`/projects/${id}/versions/${otherId}/archive`, {
      method: "POST",
    });
  });

  it("returns authenticated API errors without revalidating", async () => {
    mocks.fetch.mockRejectedValue(new ApiError(403, "Sin permisos"));
    expect(await changeProjectStatusAction(id, ProjectStatus.Closed)).toEqual({
      success: false,
      status: 403,
      error: "Sin permisos",
    });
    expect(mocks.revalidate).not.toHaveBeenCalled();
  });
});
