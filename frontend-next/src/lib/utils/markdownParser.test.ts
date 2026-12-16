import { describe, expect, it } from "vitest";
import { PrivacySettings } from "@/lib/api/client";
import { isMarkdownFile, parseModelMarkdown } from "./markdownParser";

const modelMarkdown = `# Hook Title

## A useful hook

It holds cable.

## Privacy: public

## License: MIT

## Categories: art, toys

### Tags: aiGenerated, wip, nsfw, remix
`;

describe("parseModelMarkdown", () => {
  it("reads the title, description, privacy, license, and categories", () => {
    // Arrange
    const markdown = modelMarkdown;

    // Act
    const parsed = parseModelMarkdown(markdown);

    // Assert
    expect(parsed.title).toBe("Hook Title");
    expect(parsed.description).toBe("It holds cable.");
    expect(parsed.privacy).toBe(PrivacySettings.Public);
    expect(parsed.license).toBe("MIT");
    expect(parsed.categories).toEqual(["art", "toys"]);
  });

  it("maps private and unlisted privacy values", () => {
    // Arrange
    const privateMarkdown = "# T\n\n## Privacy: private\n";
    const unlistedMarkdown = "# T\n\n## Privacy: unlisted\n";

    // Act
    const privateParsed = parseModelMarkdown(privateMarkdown);
    const unlistedParsed = parseModelMarkdown(unlistedMarkdown);

    // Assert
    expect(privateParsed.privacy).toBe(PrivacySettings.Private);
    expect(unlistedParsed.privacy).toBe(PrivacySettings.Unlisted);
  });

  it("sets the tag flags from the parser spellings", () => {
    // Arrange
    const markdown = "# T\n\n### Tags: aiGenerated, wip, nsfw, remix\n";

    // Act
    const parsed = parseModelMarkdown(markdown);

    // Assert
    expect(parsed.aiGenerated).toBe(true);
    expect(parsed.workInProgress).toBe(true);
    expect(parsed.nsfw).toBe(true);
    expect(parsed.remix).toBe(true);
  });

  it("sets the same flags from the alternate tag spellings", () => {
    // Arrange
    const markdown =
      "# T\n\n### Tags: ai-generated, ai_generated, work-in-progress, workinprogress, adult, remixed\n";

    // Act
    const parsed = parseModelMarkdown(markdown);

    // Assert
    expect(parsed.aiGenerated).toBe(true);
    expect(parsed.workInProgress).toBe(true);
    expect(parsed.nsfw).toBe(true);
    expect(parsed.remix).toBe(true);
  });

  it("keeps an HTML tag as title text", () => {
    // Arrange
    const markdown = "# <script>alert(1)</script>\n";

    // Act
    const parsed = parseModelMarkdown(markdown);

    // Assert
    expect(parsed.title).toBe("<script>alert(1)</script>");
  });
});

describe("isMarkdownFile", () => {
  it("detects markdown file names", () => {
    // Arrange
    const markdownName = "readme.md";
    const longMarkdownName = "NOTES.MARKDOWN";
    const textName = "readme.txt";

    // Act
    const markdown = isMarkdownFile(markdownName);
    const longMarkdown = isMarkdownFile(longMarkdownName);
    const text = isMarkdownFile(textName);

    // Assert
    expect(markdown).toBe(true);
    expect(longMarkdown).toBe(true);
    expect(text).toBe(false);
  });
});
