import { useEffect, useMemo, useState } from "react";
import { createRoot } from "react-dom/client";
import { Badge } from "@openai/apps-sdk-ui/components/Badge";
import { Button } from "@openai/apps-sdk-ui/components/Button";
import { Image } from "@openai/apps-sdk-ui/components/Image";
import { Input } from "@openai/apps-sdk-ui/components/Input";
import { Select } from "@openai/apps-sdk-ui/components/Select";
import { ShimmerText } from "@openai/apps-sdk-ui/components/ShimmerText";
import { useOpenAiGlobal } from "./use-openai-global";
import { useWidgetState } from "./use-widget-state";
import type { UnknownObject } from "./types";
import "./styles.css";

const DEFAULT_FORM = {
  customerName: "",
  customerEmail: "",
  customerPhone: "",
  startDate: "",
  endDate: "",
};

type Vehicle = {
  id: number;
  year: number;
  make: string;
  model: string;
  category?: string;
  engineSize?: number;
  dailyRate?: number;
  color?: string;
  location?: string;
  imageUrl?: string | null;
  description?: string;
  isAvailable?: boolean;
};

type SearchQuery = {
  category?: string;
  minDailyRate?: number;
  maxDailyRate?: number;
  make?: string;
  location?: string;
};

type Reservation = {
  id: number;
  vehicleName: string;
  customerName: string;
  customerEmail: string;
  customerPhone: string;
  startDate: string;
  endDate: string;
  totalCost: number;
  status: string;
};

type ToolPayload = {
  vehicles?: Vehicle[];
  totalCount?: number;
  page?: number;
  totalPages?: number;
  query?: SearchQuery;
  reservation?: Reservation;
  message?: string;
} & UnknownObject;

type WidgetState = {
  vehicles?: Vehicle[];
  totalCount?: number;
  page?: number;
  totalPages?: number;
  query?: SearchQuery | null;
  selectedVehicleId?: number | null;
  form?: typeof DEFAULT_FORM;
  lastReservation?: Reservation | null;
};

function formatMoney(value?: number, locale?: string) {
  if (value == null || Number.isNaN(value)) return "—";
  return `$${value.toLocaleString(locale || undefined, { minimumFractionDigits: 0 })}`;
}

function formatDate(value?: string, locale?: string) {
  if (!value) return "—";
  const date = new Date(value);
  if (Number.isNaN(date.getTime())) return value;
  return date.toLocaleDateString(locale || undefined, { month: "short", day: "numeric", year: "numeric" });
}

function VehicleCard({ vehicle, selected, onSelect }: { vehicle: Vehicle; selected: boolean; onSelect: (id: number) => void }) {
  const ribbon = vehicle.isAvailable ? "Available" : "Not available";
  return (
    <article className={`vehicle-card ${selected ? "selected" : ""}`} onClick={() => onSelect(vehicle.id)}>
      <div className="title">
        <div>
          <div className="kicker">{vehicle.category ?? "Motorcycle"}</div>
          <h3>
            {vehicle.year} {vehicle.make} {vehicle.model}
          </h3>
        </div>
        <div className="price">{formatMoney(vehicle.dailyRate)}/day</div>
      </div>
      <div className="meta-row">
        <Badge color={vehicle.isAvailable ? "success" : "danger"} variant="soft">{ribbon}</Badge>
        {vehicle.location ? <Badge variant="soft">{vehicle.location}</Badge> : null}
        {vehicle.engineSize ? <Badge variant="soft">{vehicle.engineSize}cc</Badge> : null}
        {vehicle.color ? <Badge variant="soft">{vehicle.color}</Badge> : null}
      </div>
      <div>
        <Image
          src={vehicle.imageUrl || undefined}
          alt={`${vehicle.year} ${vehicle.make} ${vehicle.model}`}
          aspectRatio="16/9"
          radius="xl"
          fallback={<ShimmerText width="80%" />}
          className="w-full"
        />
      </div>
      {vehicle.description ? <p className="description">{vehicle.description}</p> : null}
    </article>
  );
}

function ReservationSummary({ reservation }: { reservation: Reservation }) {
  return (
    <div className="status-card">
      <strong>Reservation #{reservation.id}</strong>
      <div className="small-note">{reservation.vehicleName}</div>
      <div className="small-note">{formatDate(reservation.startDate)} → {formatDate(reservation.endDate)}</div>
      <div className="small-note">Status: {reservation.status}</div>
      <div className="small-note">Total: {formatMoney(reservation.totalCost)}</div>
    </div>
  );
}

function App() {
  const toolOutput = useOpenAiGlobal("toolOutput") as ToolPayload | null;
  const theme = useOpenAiGlobal("theme"); // "light" | "dark"
  const displayMode = useOpenAiGlobal("displayMode"); // "inline" | "fullscreen" | "pip"
  const locale = useOpenAiGlobal("locale"); // e.g., "en-US"

  const [widgetState, setWidgetState] = useWidgetState<WidgetState>(() => ({
    vehicles: [],
    query: null,
    selectedVehicleId: null,
    form: { ...DEFAULT_FORM },
    lastReservation: null,
  }));
  const [filters, setFilters] = useState<SearchQuery>({});
  const [status, setStatus] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [submitting, setSubmitting] = useState(false);

  // Apply theme and display mode to root element
  useEffect(() => {
    if (theme) {
      document.documentElement.setAttribute('data-theme', theme);
    }
    if (displayMode) {
      document.documentElement.setAttribute('data-display-mode', displayMode);
    }
  }, [theme, displayMode]);

  useEffect(() => {
    if (!toolOutput) return;

    setWidgetState((prev) => {
      const nextVehicles = toolOutput.vehicles ?? prev?.vehicles ?? [];
      const selectedVehicleId = prev?.selectedVehicleId ?? nextVehicles[0]?.id ?? null;

      const nextState: WidgetState = {
        ...prev,
        vehicles: nextVehicles,
        totalCount: toolOutput.totalCount ?? prev?.totalCount,
        page: toolOutput.page ?? prev?.page,
        totalPages: toolOutput.totalPages ?? prev?.totalPages,
        query: toolOutput.query ?? prev?.query ?? null,
        selectedVehicleId,
        lastReservation: toolOutput.reservation ?? prev?.lastReservation ?? null,
        form: prev?.form ?? { ...DEFAULT_FORM },
      };

      if (toolOutput.reservation) {
        nextState.form = { ...DEFAULT_FORM };
      }

      if (toolOutput.query) {
        setFilters(toolOutput.query);
      }

      if (toolOutput.message) {
        setStatus(toolOutput.message);
      }

      return nextState;
    });
  }, [toolOutput, setWidgetState]);

  const vehicles = widgetState?.vehicles ?? [];
  const selectedVehicle = useMemo(() => {
    return vehicles.find((v) => v.id === widgetState?.selectedVehicleId) ?? vehicles[0];
  }, [vehicles, widgetState?.selectedVehicleId]);

  const form = widgetState?.form ?? { ...DEFAULT_FORM };

  const handleFormChange = (key: keyof typeof DEFAULT_FORM, value: string) => {
    setWidgetState((prev) => ({
      ...prev,
      form: { ...(prev?.form ?? DEFAULT_FORM), [key]: value },
    }));
  };

  const handleSelectVehicle = (id: number) => {
    setWidgetState((prev) => ({ ...prev, selectedVehicleId: id }));
  };

  const handleRefreshSearch = async () => {
    setStatus("Requesting fresh results...");
    setError(null);
    try {
      await window.openai?.callTool?.("search-vehicles", {
        ...filters,
        minDailyRate: filters.minDailyRate ? Number(filters.minDailyRate) : undefined,
        maxDailyRate: filters.maxDailyRate ? Number(filters.maxDailyRate) : undefined,
      });
    } catch (err) {
      setError(`Search failed: ${(err as Error).message}`);
    }
  };

  const handleReserve = async () => {
    setError(null);
    setStatus(null);
    if (!selectedVehicle) {
      setError("Select a vehicle first");
      return;
    }

    const payload = {
      vehicleId: selectedVehicle.id,
      customerName: form.customerName.trim(),
      customerEmail: form.customerEmail.trim(),
      customerPhone: form.customerPhone.trim(),
      startDate: form.startDate,
      endDate: form.endDate,
    };

    if (!payload.customerName || !payload.customerEmail || !payload.customerPhone || !payload.startDate || !payload.endDate) {
      setError("Fill out all reservation fields");
      return;
    }

    setSubmitting(true);
    try {
      await window.openai?.callTool?.("create-reservation", payload);
      setStatus("Reservation requested. Waiting for confirmation...");
    } catch (err) {
      setError(`Reservation failed: ${(err as Error).message}`);
    } finally {
      setSubmitting(false);
    }
  };

  // Optimize layout based on display mode
  const isCompact = displayMode === "inline" || displayMode === "pip";

  return (
    <div className={`app-shell ${isCompact ? "compact" : ""}`}>
      <div className={`layout ${isCompact ? "single-column" : ""}`}>
        <section className="panel">
          <div className="panel-header">
            <h2>Available Vehicles</h2>
            <div className="toolbar">
              <div className="input-inline">
                <Input
                  placeholder="Make (e.g. Yamaha)"
                  value={filters.make ?? ""}
                  onChange={(e) => setFilters((prev) => ({ ...prev, make: e.target.value }))}
                  size="sm"
                  aria-label="Filter by make"
                />
                <Input
                  placeholder="Location"
                  value={filters.location ?? ""}
                  onChange={(e) => setFilters((prev) => ({ ...prev, location: e.target.value }))}
                  size="sm"
                  aria-label="Filter by location"
                />
                <Select
                  value={filters.category ?? ""}
                  placeholder="Category"
                  onChange={(option) => setFilters((prev) => ({ ...prev, category: option.value || undefined }))}
                  size="sm"
                  options={[
                    { value: "", label: "All categories" },
                    { value: "Sport", label: "Sport" },
                    { value: "Cruiser", label: "Cruiser" },
                    { value: "Touring", label: "Touring" },
                    { value: "Adventure", label: "Adventure" },
                    { value: "Standard", label: "Standard" },
                    { value: "Scooter", label: "Scooter" },
                  ]}
                />
              </div>
              <div className="input-inline">
                <Input
                  placeholder="Min rate"
                  inputMode="numeric"
                  size="sm"
                  value={filters.minDailyRate?.toString() ?? ""}
                  onChange={(e) => setFilters((prev) => ({ ...prev, minDailyRate: e.target.value ? Number(e.target.value) : undefined }))}
                />
                <Input
                  placeholder="Max rate"
                  inputMode="numeric"
                  size="sm"
                  value={filters.maxDailyRate?.toString() ?? ""}
                  onChange={(e) => setFilters((prev) => ({ ...prev, maxDailyRate: e.target.value ? Number(e.target.value) : undefined }))}
                />
                <Button size="sm" color="primary" onClick={handleRefreshSearch} disabled={!window.openai?.callTool}>Refresh results</Button>
              </div>
            </div>
          </div>
          <div className="panel-body">
            {vehicles.length === 0 ? (
              <div className="muted">Ask for vehicles in chat or click Refresh to load options.</div>
            ) : (
              <div className="grid">
                {vehicles.map((vehicle) => (
                  <VehicleCard
                    key={vehicle.id}
                    vehicle={vehicle}
                    selected={vehicle.id === selectedVehicle?.id}
                    onSelect={handleSelectVehicle}
                  />
                ))}
              </div>
            )}
          </div>
        </section>

        <section className="panel">
          <div className="panel-header">
            <div>
              <p className="kicker">Reserve</p>
              <h2>{selectedVehicle ? `${selectedVehicle.year} ${selectedVehicle.make} ${selectedVehicle.model}` : "Pick a vehicle"}</h2>
              <p className="helper">Submit a reservation directly from ChatGPT. We'll confirm in the thread.</p>
            </div>
          </div>
          <div className="panel-body">
            {error ? <div className="status-card" style={{ background: "#7f1d1d" }}>{error}</div> : null}
            {widgetState?.lastReservation ? <ReservationSummary reservation={widgetState.lastReservation} /> : null}

            <div className="form">
              <div className="field">
                <label htmlFor="customerName">Full name</label>
                <Input
                  id="customerName"
                  placeholder="Jordan Lee"
                  value={form.customerName}
                  onChange={(e) => handleFormChange("customerName", e.target.value)}
                />
              </div>
              <div className="field">
                <label htmlFor="customerEmail">Email</label>
                <Input
                  id="customerEmail"
                  type="email"
                  placeholder="you@example.com"
                  value={form.customerEmail}
                  onChange={(e) => handleFormChange("customerEmail", e.target.value)}
                />
              </div>
              <div className="field">
                <label htmlFor="customerPhone">Phone</label>
                <Input
                  id="customerPhone"
                  placeholder="+1 555 123 4567"
                  value={form.customerPhone}
                  onChange={(e) => handleFormChange("customerPhone", e.target.value)}
                />
              </div>
              <div className="field" style={{ display: "grid", gridTemplateColumns: "repeat(auto-fit, minmax(140px, 1fr))", gap: 12 }}>
                <div>
                  <label htmlFor="startDate">Start date</label>
                  <Input
                    id="startDate"
                    type="date"
                    value={form.startDate}
                    onChange={(e) => handleFormChange("startDate", e.target.value)}
                  />
                </div>
                <div>
                  <label htmlFor="endDate">End date</label>
                  <Input
                    id="endDate"
                    type="date"
                    value={form.endDate}
                    onChange={(e) => handleFormChange("endDate", e.target.value)}
                  />
                </div>
              </div>
              <Button color="primary" block onClick={handleReserve} loading={submitting} disabled={!selectedVehicle}>
                Reserve this ride
              </Button>
              <p className="helper">We call the MotoGPT reservation tool behind the scenes. You will see confirmation inline.</p>
              {status ? <div className="muted">{status}</div> : null}
            </div>
          </div>
        </section>
      </div>
    </div>
  );
}

const container = document.getElementById("root");
if (container) {
  const root = createRoot(container);
  root.render(<App />);
}
