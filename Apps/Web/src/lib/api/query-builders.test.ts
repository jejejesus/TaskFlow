import { describe, expect, it } from "vitest";
import { buildActivityQuery, ActivityEventType } from "./activity";
import { buildNotificationQuery, NotificationType } from "./notifications";

describe("activity query builder", () => {
  it("serializes pagination and filters", () => {
    expect(
      buildActivityQuery({
        Page: 2,
        PageSize: 20,
        TeamId: "team-1",
        ProjectId: "project-1",
        Type: ActivityEventType.MentionCreated,
      }),
    ).toBe("?Page=2&PageSize=20&TeamId=team-1&ProjectId=project-1&Type=18");
  });

  it("omits empty filters", () => {
    expect(buildActivityQuery()).toBe("");
    expect(buildActivityQuery({ TeamId: "", ProjectId: "" })).toBe("");
  });
});

describe("notification query builder", () => {
  it("serializes pagination, read state and type", () => {
    expect(
      buildNotificationQuery({
        Page: 3,
        PageSize: 10,
        IsRead: false,
        Type: NotificationType.Mention,
      }),
    ).toBe("?Page=3&PageSize=10&IsRead=false&Type=1");
  });

  it("keeps false read states and omits absent values", () => {
    expect(buildNotificationQuery({ IsRead: true })).toBe("?IsRead=true");
    expect(buildNotificationQuery()).toBe("");
  });
});
