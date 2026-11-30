import { describe, it, expect, vi } from "vitest";
import userEvent from "@testing-library/user-event";
import { render, screen, waitFor } from "@/test/test-utils";
import LoginPage from "./page";

const mockAssign = vi.fn();

const mockSearchParamsGet = vi.fn((key: string): string | null =>
  key === "redirect" ? null : null
);

const mockFetchRegistrationStatus = vi.fn();

vi.mock("@/lib/services/registrationService", async (importOriginal) => {
  const actual = await importOriginal<typeof import("@/lib/services/registrationService")>();
  return {
    ...actual,
    fetchRegistrationStatus: () => mockFetchRegistrationStatus(),
  };
});

vi.mock("next/navigation", () => ({
  useSearchParams: () => ({ get: mockSearchParamsGet }),
}));

async function submitCredentials(
  user: ReturnType<typeof userEvent.setup>,
  emailOrUsername = "user@test.com",
  password = "secret"
) {
  await user.type(screen.getByLabelText(/email or username/i), emailOrUsername);
  await user.type(screen.getByLabelText(/^password$/i), password);
  await user.click(screen.getByRole("button", { name: /sign in/i }));
}

describe("LoginPage", () => {
  const originalLocation = window.location;

  beforeEach(() => {
    mockAssign.mockReset();
    Object.defineProperty(window, "location", {
      configurable: true,
      value: {
        origin: "https://app.example.com",
        href: "https://app.example.com/login",
        assign: mockAssign,
      },
    });
    mockSearchParamsGet.mockImplementation((key: string): string | null =>
      key === "redirect" ? null : null
    );
    mockFetchRegistrationStatus.mockResolvedValue(null);
  });

  afterEach(() => {
    Object.defineProperty(window, "location", {
      configurable: true,
      value: originalLocation,
    });
  });

  it("shows create account link when public registration is open", async () => {
    // Arrange
    mockFetchRegistrationStatus.mockResolvedValue(true);

    // Act
    render(<LoginPage />, {
      mockAuth: { user: null, login: vi.fn().mockResolvedValue({ success: true }) },
    });

    // Assert
    expect(await screen.findByRole("link", { name: /create an account/i })).toHaveAttribute(
      "href",
      "/register"
    );
  });

  it("hides create account link when public registration is closed", async () => {
    // Arrange
    mockFetchRegistrationStatus.mockResolvedValue(false);

    // Act
    render(<LoginPage />, {
      mockAuth: { user: null, login: vi.fn().mockResolvedValue({ success: true }) },
    });

    // Assert
    await screen.findByRole("button", { name: /sign in/i });
    expect(screen.queryByRole("link", { name: /create an account/i })).not.toBeInTheDocument();
  });

  it("moves keyboard focus from username to password, sign in, then the footer links", async () => {
    // Arrange
    mockFetchRegistrationStatus.mockResolvedValue(true);
    const user = userEvent.setup();
    render(<LoginPage />, {
      mockAuth: { user: null, login: vi.fn().mockResolvedValue({ success: true }) },
    });
    await screen.findByRole("link", { name: /create an account/i });

    // Act
    const focusOrder: Element[] = [];
    for (let step = 0; step < 5; step += 1) {
      await user.tab();
      focusOrder.push(document.activeElement as Element);
    }

    // Assert
    expect(focusOrder[0]).toBe(screen.getByLabelText(/email or username/i));
    expect(focusOrder[1]).toBe(screen.getByLabelText(/^password$/i));
    expect(focusOrder[2]).toBe(screen.getByRole("button", { name: /sign in/i }));
    expect(focusOrder[3]).toBe(screen.getByRole("link", { name: /forgot password/i }));
    expect(focusOrder[4]).toBe(screen.getByRole("link", { name: /create an account/i }));
  });

  it("renders form with heading and inputs", () => {
    // Arrange
    const login = vi.fn().mockResolvedValue({ success: true });

    // Act
    render(<LoginPage />, { mockAuth: { user: null, login } });

    // Assert
    expect(screen.getByRole("heading", { name: /welcome back/i })).toBeInTheDocument();
    expect(screen.getByLabelText(/email or username/i)).toBeInTheDocument();
    expect(screen.getByLabelText(/^password$/i)).toBeInTheDocument();
    expect(screen.getByRole("link", { name: /forgot password/i })).toHaveAttribute(
      "href",
      "/forgot-password"
    );
    expect(screen.getByRole("button", { name: /sign in/i })).toBeInTheDocument();
  });

  it("toggles password visibility", async () => {
    // Arrange
    const login = vi.fn().mockResolvedValue({ success: true });
    const user = userEvent.setup();
    render(<LoginPage />, { mockAuth: { user: null, login } });

    // Act
    await user.click(screen.getByRole("button", { name: /show password/i }));

    // Assert
    expect(screen.getByLabelText(/^password$/i)).toHaveAttribute("type", "text");
    expect(screen.getByRole("button", { name: /hide password/i })).toBeInTheDocument();
  });

  it("shows error when login fails", async () => {
    // Arrange
    const login = vi.fn().mockResolvedValue({ success: false, error: "Invalid credentials" });
    const user = userEvent.setup();
    render(<LoginPage />, { mockAuth: { user: null, login } });

    // Act
    await submitCredentials(user, "test@example.com", "wrongpassword");

    // Assert
    expect(await screen.findByRole("alert")).toHaveTextContent("Invalid credentials");
  });

  it("calls login with credentials on submit", async () => {
    // Arrange
    const login = vi.fn().mockResolvedValue({ success: true });
    const user = userEvent.setup();
    render(<LoginPage />, { mockAuth: { user: null, login } });

    // Act
    await submitCredentials(user);

    // Assert
    expect(login).toHaveBeenCalledWith("user@test.com", "secret");
  });

  it("redirects to / on successful login", async () => {
    // Arrange
    const login = vi.fn().mockResolvedValue({ success: true });
    const user = userEvent.setup();
    render(<LoginPage />, { mockAuth: { user: null, login } });

    // Act
    await submitCredentials(user);

    // Assert
    await waitFor(() => {
      expect(mockAssign).toHaveBeenCalledWith("/");
    });
  });

  it("shows authenticator step when login requires two-factor", async () => {
    // Arrange
    const login = vi.fn().mockResolvedValue({ success: false, requiresTwoFactor: true });
    const user = userEvent.setup();
    render(<LoginPage />, { mockAuth: { user: null, login } });

    // Act
    await submitCredentials(user);

    // Assert
    expect(await screen.findByLabelText(/authentication code/i)).toBeInTheDocument();
    expect(screen.getByText(/step 2 of 2/i)).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /^verify$/i })).toBeInTheDocument();
    expect(screen.getByRole("button", { name: /^back$/i })).toBeInTheDocument();
  });

  it("submits the two-factor token when the sixth digit is entered", async () => {
    // Arrange
    const login = vi
      .fn()
      .mockResolvedValueOnce({ success: false, requiresTwoFactor: true })
      .mockResolvedValueOnce({ success: true });
    const user = userEvent.setup();
    render(<LoginPage />, { mockAuth: { user: null, login } });
    await submitCredentials(user);
    const codeInput = await screen.findByLabelText(/authentication code/i);

    // Act
    await user.type(codeInput, "123456");

    // Assert
    await waitFor(() => {
      expect(login).toHaveBeenLastCalledWith("user@test.com", "secret", {
        twoFactorToken: "123456",
      });
    });
    expect(login).toHaveBeenCalledTimes(2);
    await waitFor(() => {
      expect(mockAssign).toHaveBeenCalledWith("/");
    });
  });

  it("shows error and clears the code when two-factor verification fails", async () => {
    // Arrange
    const login = vi
      .fn()
      .mockResolvedValueOnce({ success: false, requiresTwoFactor: true })
      .mockResolvedValueOnce({ success: false, error: "Invalid two-factor authentication code" });
    const user = userEvent.setup();
    render(<LoginPage />, { mockAuth: { user: null, login } });
    await submitCredentials(user);
    const codeInput = await screen.findByLabelText(/authentication code/i);

    // Act
    await user.type(codeInput, "999999");

    // Assert
    expect(
      await screen.findByText("Invalid two-factor authentication code")
    ).toBeInTheDocument();
    expect(screen.getByLabelText(/authentication code/i)).toHaveValue("");
    expect(screen.getByLabelText(/authentication code/i)).toHaveAttribute("aria-invalid", "true");
  });

  it("shows error when verify is pressed with an incomplete code", async () => {
    // Arrange
    const login = vi.fn().mockResolvedValueOnce({ success: false, requiresTwoFactor: true });
    const user = userEvent.setup();
    render(<LoginPage />, { mockAuth: { user: null, login } });
    await submitCredentials(user);
    const codeInput = await screen.findByLabelText(/authentication code/i);
    await user.type(codeInput, "123");

    // Act
    await user.click(screen.getByRole("button", { name: /^verify$/i }));

    // Assert
    expect(
      await screen.findByText("Enter the 6-digit code from your authenticator app.")
    ).toBeInTheDocument();
    expect(login).toHaveBeenCalledTimes(1);
  });

  it("returns to the credentials step when back is pressed", async () => {
    // Arrange
    const login = vi.fn().mockResolvedValueOnce({ success: false, requiresTwoFactor: true });
    const user = userEvent.setup();
    render(<LoginPage />, { mockAuth: { user: null, login } });
    await submitCredentials(user);
    await screen.findByLabelText(/authentication code/i);

    // Act
    await user.click(screen.getByRole("button", { name: /^back$/i }));

    // Assert
    expect(screen.getByRole("button", { name: /sign in/i })).toBeInTheDocument();
    expect(screen.queryByLabelText(/authentication code/i)).not.toBeInTheDocument();
  });

  it("does not redirect to protocol-relative paths after successful login", async () => {
    // Arrange
    mockSearchParamsGet.mockImplementation((key: string): string | null =>
      key === "redirect" ? "//evil.example/phish" : null
    );
    const login = vi.fn().mockResolvedValue({ success: true });
    const user = userEvent.setup();
    render(<LoginPage />, { mockAuth: { user: null, login } });

    // Act
    await submitCredentials(user);

    // Assert
    await waitFor(() => {
      expect(mockAssign).toHaveBeenCalledWith("/");
    });
  });

  it("redirects to safe redirect query path after successful login", async () => {
    // Arrange
    mockSearchParamsGet.mockImplementation((key: string): string | null =>
      key === "redirect" ? "/dashboard" : null
    );
    const login = vi.fn().mockResolvedValue({ success: true });
    const user = userEvent.setup();
    render(<LoginPage />, { mockAuth: { user: null, login } });

    // Act
    await submitCredentials(user);

    // Assert
    await waitFor(() => {
      expect(mockAssign).toHaveBeenCalledWith("/dashboard");
    });
  });

  it("redirects to setup when first-time setup is required for an admin", async () => {
    // Arrange
    const login = vi.fn().mockResolvedValue({
      success: true,
      requiresFirstTimeSetup: true,
      isAdmin: true,
    });
    const user = userEvent.setup();
    render(<LoginPage />, { mockAuth: { user: null, login } });

    // Act
    await submitCredentials(user, "admin@test.com");

    // Assert
    await waitFor(() => {
      expect(mockAssign).toHaveBeenCalledWith("/setup");
    });
  });

  it("does not redirect non-admins to setup when first-time setup flag is set", async () => {
    // Arrange
    const login = vi.fn().mockResolvedValue({
      success: true,
      requiresFirstTimeSetup: true,
      isAdmin: false,
    });
    const user = userEvent.setup();
    render(<LoginPage />, { mockAuth: { user: null, login } });

    // Act
    await submitCredentials(user);

    // Assert
    await waitFor(() => {
      expect(mockAssign).toHaveBeenCalledWith("/");
    });
  });

  it("calls login with backup code when using backup flow", async () => {
    // Arrange
    const login = vi
      .fn()
      .mockResolvedValueOnce({ success: false, requiresTwoFactor: true })
      .mockResolvedValueOnce({ success: true });
    const user = userEvent.setup();
    render(<LoginPage />, { mockAuth: { user: null, login } });
    await submitCredentials(user);
    await screen.findByLabelText(/authentication code/i);
    await user.click(screen.getByRole("button", { name: /use a backup code instead/i }));
    await user.type(screen.getByLabelText(/backup code/i), "ABCD-1234");

    // Act
    await user.click(screen.getByRole("button", { name: /^verify$/i }));

    // Assert
    await waitFor(() => {
      expect(login).toHaveBeenLastCalledWith("user@test.com", "secret", {
        backupCode: "ABCD-1234",
      });
    });
  });

  it("switches back to the authenticator code from the backup flow", async () => {
    // Arrange
    const login = vi.fn().mockResolvedValueOnce({ success: false, requiresTwoFactor: true });
    const user = userEvent.setup();
    render(<LoginPage />, { mockAuth: { user: null, login } });
    await submitCredentials(user);
    await screen.findByLabelText(/authentication code/i);
    await user.click(screen.getByRole("button", { name: /use a backup code instead/i }));

    // Act
    await user.click(screen.getByRole("button", { name: /use authenticator app instead/i }));

    // Assert
    expect(screen.getByLabelText(/authentication code/i)).toBeInTheDocument();
    expect(screen.queryByLabelText(/backup code/i)).not.toBeInTheDocument();
  });
});
