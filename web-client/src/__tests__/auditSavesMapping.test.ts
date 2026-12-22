import { describe, expect, it } from "vitest";
import type { AuditSavesResult } from "../api/types";

describe("AuditSavesResult contract", () => {
  it("matches server CharacterSaveAuditSummaryDto field shape", () => {
    const payload: AuditSavesResult = {
      totalScanned: 4,
      cleanCount: 3,
      hardErrorCount: 1,
      warningCount: 2,
      issues: [
        {
          characterId: "00000000-0000-0000-0000-000000000001",
          characterName: "BrokenHero",
          hardErrors: 1,
          warnings: 2,
          codes: ["missing_base_item", "negative_stat"],
        },
      ],
    };

    expect(payload.totalScanned).toBe(4);
    expect(payload.cleanCount).toBe(3);
    expect(payload.issues[0].codes).toEqual(["missing_base_item", "negative_stat"]);
  });
});
