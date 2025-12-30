import { useEffect, useLayoutEffect, useMemo, useState } from "react";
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

const DEFAULT_RADIUS_KM = 50;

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
  latitude?: number | null;
  longitude?: number | null;
  distanceKm?: number | null;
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
  latitude?: number;
  longitude?: number;
  radiusKm?: number;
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
  lastReservation?: Reservation | null;
};

type Coordinates = {
  latitude: number;
  longitude: number;
  accuracy?: number;
};

type LocationStatus = "idle" | "requesting" | "granted" | "denied" | "unavailable" | "error";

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

function formatDistance(value?: number | null) {
  if (value == null || Number.isNaN(value)) return null;
  return `${value.toFixed(1)} km away`;
}

// Simple icon component using Unicode/emoji
function Icon({ name }: { name: string }) {
  const icons: Record<string, string> = {
    engine: "⚙️",
    location: "📍",
    distance: "🗺️",
    fuel: "⛽",
    transmission: "🔧",
    color: "🎨",
    calendar: "📅",
  };
  return <span className="spec-badge-icon">{icons[name] || "•"}</span>;
}

// Generate rating based on vehicle category and price
// This is a mock - could be replaced with real ratings from API
function generateRating(vehicle: Vehicle): { score: number; label: string; reviews: number } {
  // Higher-end categories and prices get better ratings
  const categoryBonus = {
    Sport: 0.5,
    Touring: 0.4,
    Adventure: 0.3,
    Cruiser: 0.2,
    Standard: 0.1,
    Scooter: 0,
  }[vehicle.category || "Standard"] || 0;

  const priceBonus = (vehicle.dailyRate || 0) > 150 ? 0.3 : (vehicle.dailyRate || 0) > 100 ? 0.2 : 0.1;

  const baseScore = 7.5 + categoryBonus + priceBonus + (Math.random() * 0.5);
  const score = Math.min(9.9, Math.round(baseScore * 10) / 10);

  const label = score >= 9 ? "Superb" : score >= 8.5 ? "Excellent" : score >= 8 ? "Very Good" : "Good";
  const reviews = Math.floor(Math.random() * 200) + 50;

  return { score, label, reviews };
}

function VehicleCard({
  vehicle,
  selected,
  onSelect,
  onBookNow
}: {
  vehicle: Vehicle;
  selected: boolean;
  onSelect: (id: number) => void;
  onBookNow: (vehicle: Vehicle) => void;
}) {
  const distanceLabel = formatDistance(vehicle.distanceKm ?? undefined);
  const rating = generateRating(vehicle);

  return (
    <article className={`vehicle-card ${selected ? "selected" : ""}`} onClick={() => onSelect(vehicle.id)}>
      <div className="vehicle-card-image">
        <Image
          src={vehicle.imageUrl || undefined}
          alt={`${vehicle.year} ${vehicle.make} ${vehicle.model}`}
          aspectRatio="4/3"
          radius="none"
          fallback={<ShimmerText>Loading...</ShimmerText>}
          className="w-full"
        />

        {/* Category badge - top left */}
        {vehicle.category && (
          <div className="category-badge">
            {vehicle.category}
          </div>
        )}

        {/* Availability badge - top right */}
        <div className="availability-badge">
          <Badge color={vehicle.isAvailable ? "success" : "danger"} variant="solid">
            {vehicle.isAvailable ? "Available" : "Not available"}
          </Badge>
        </div>
      </div>

      <div className="vehicle-card-content">
        {/* Rating badge */}
        <div className="rating-badge">
          <span className="rating-score">{rating.score}</span>
          <div style={{ display: 'flex', flexDirection: 'column', alignItems: 'flex-start' }}>
            <span className="rating-label">{rating.label}</span>
            <span className="rating-label" style={{ opacity: 0.8, fontSize: '10px' }}>
              {rating.reviews} reviews
            </span>
          </div>
        </div>

        {/* Title */}
        <div className="vehicle-card-header">
          <h3 className="vehicle-card-title">
            {vehicle.year} {vehicle.make} {vehicle.model}
          </h3>
          {vehicle.location && (
            <p className="vehicle-card-subtitle">
              <Icon name="location" /> {vehicle.location}
              {distanceLabel && ` • ${distanceLabel}`}
            </p>
          )}
        </div>

        {/* Specification badges */}
        <div className="spec-badges">
          {vehicle.engineSize && (
            <div className="spec-badge">
              <Icon name="engine" />
              <span>{vehicle.engineSize}cc</span>
            </div>
          )}
          {vehicle.color && (
            <div className="spec-badge">
              <Icon name="color" />
              <span>{vehicle.color}</span>
            </div>
          )}
          {distanceLabel && (
            <div className="spec-badge">
              <Icon name="distance" />
              <span>{distanceLabel}</span>
            </div>
          )}
        </div>

        {/* Description */}
        {vehicle.description && (
          <p className="description">{vehicle.description}</p>
        )}

        {/* Price display */}
        <div className="vehicle-card-price">
          <span className="price-label">Price per day</span>
          <div style={{ display: 'flex', alignItems: 'baseline', gap: '6px' }}>
            <span className="price-amount">{formatMoney(vehicle.dailyRate)}</span>
            <span className="price-period">/day</span>
          </div>
        </div>

        {/* CTA Button */}
        <Button
          color="primary"
          block
          size="md"
          onClick={(e) => {
            e.stopPropagation();
            onBookNow(vehicle);
          }}
          disabled={!vehicle.isAvailable}
        >
          {vehicle.isAvailable ? "Book Test Ride" : "Not Available"}
        </Button>
      </div>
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
    lastReservation: null,
  }));
  const [filters, setFilters] = useState<SearchQuery>({ radiusKm: DEFAULT_RADIUS_KM });
  const [status, setStatus] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [userLocation, setUserLocation] = useState<Coordinates | null>(null);
  const [locationStatus, setLocationStatus] = useState<LocationStatus>("idle");
  const [isSearching, setIsSearching] = useState(true); // Start with loading state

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

    setIsSearching(false); // Clear loading state when results arrive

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
      };

      if (toolOutput.query) {
        setFilters((prevFilters) => ({
          ...prevFilters,
          ...toolOutput.query,
          radiusKm: toolOutput.query.radiusKm ?? prevFilters.radiusKm ?? DEFAULT_RADIUS_KM,
        }));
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

  const handleSelectVehicle = (id: number) => {
    setWidgetState((prev) => ({ ...prev, selectedVehicleId: id }));
  };

  const handleRefreshSearch = async (overrideLocation?: { latitude: number; longitude: number; radiusKm?: number }) => {
    setIsSearching(true); // Start loading state
    setStatus("Requesting fresh results...");
    setError(null);

    const radiusInput = overrideLocation?.radiusKm ?? filters.radiusKm;
    const radius = radiusInput && radiusInput > 0 ? radiusInput : DEFAULT_RADIUS_KM;
    const locationToSend = overrideLocation
      ?? (userLocation
        ? { latitude: userLocation.latitude, longitude: userLocation.longitude, radiusKm: radius }
        : (filters.latitude != null && filters.longitude != null
            ? { latitude: filters.latitude, longitude: filters.longitude, radiusKm: filters.radiusKm ?? radius }
            : null));

    const payload: Record<string, unknown> = {
      ...filters,
      minDailyRate: filters.minDailyRate ? Number(filters.minDailyRate) : undefined,
      maxDailyRate: filters.maxDailyRate ? Number(filters.maxDailyRate) : undefined,
      radiusKm: radius,
    };

    if (locationToSend) {
      payload.latitude = locationToSend.latitude;
      payload.longitude = locationToSend.longitude;
      payload.radiusKm = locationToSend.radiusKm ?? radius;
    } else {
      delete payload.latitude;
      delete payload.longitude;
    }

    try {
      await window.openai?.callTool?.("search-vehicles", payload);
    } catch (err) {
      setError(`Search failed: ${(err as Error).message}`);
      setIsSearching(false); // Clear loading state on error
    }
  };

  const handleBookNow = async (vehicle: Vehicle) => {
    const message = `I want to book the ${vehicle.year} ${vehicle.make} ${vehicle.model} for a test ride.`;
    try {
      await window.openai?.sendFollowUpMessage?.({ prompt: message });
    } catch (err) {
      setError(`Failed to send booking request: ${(err as Error).message}`);
    }
  };

  const handleRequestLocation = () => {
    if (typeof navigator === "undefined" || !navigator.geolocation) {
      setLocationStatus("unavailable");
      setError("Location services are not available in this browser.");
      return;
    }

    setLocationStatus("requesting");
    const radius = filters.radiusKm ?? DEFAULT_RADIUS_KM;

    navigator.geolocation.getCurrentPosition(
      async (position) => {
        const coords: Coordinates = {
          latitude: position.coords.latitude,
          longitude: position.coords.longitude,
          accuracy: position.coords.accuracy,
        };

        setUserLocation(coords);
        setFilters((prev) => ({
          ...prev,
          latitude: coords.latitude,
          longitude: coords.longitude,
          radiusKm: prev.radiusKm ?? DEFAULT_RADIUS_KM,
        }));
        setLocationStatus("granted");
        setStatus(`Using your location to find rides within ${Math.round(radius)} km.`);

        try {
          await window.openai?.sendFollowUpMessage?.({
            prompt: `The user consented to share their location for MotoGPT searches. Coordinates: ${coords.latitude.toFixed(5)}, ${coords.longitude.toFixed(5)} (accuracy ±${Math.round(coords.accuracy ?? 0)}m). Use this for nearby vehicle searches within roughly ${Math.round(radius)} km.`,
          });
        } catch (err) {
          setError(`Shared location but failed to notify chat: ${(err as Error).message}`);
        }

        await handleRefreshSearch({ latitude: coords.latitude, longitude: coords.longitude, radiusKm: radius });
      },
      (geoError) => {
        if (geoError.code === 1) {
          setLocationStatus("denied");
          setStatus("Location permission denied. You can retry or type a city/ZIP instead.");
        } else {
          setLocationStatus("error");
          setError(`Unable to get location: ${geoError.message}`);
        }
      },
      { enableHighAccuracy: false, timeout: 10000, maximumAge: 300000 }
    );
  };

  const handleClearLocation = () => {
    setUserLocation(null);
    setLocationStatus("idle");
    setFilters((prev) => {
      const { latitude: _lat, longitude: _lng, ...rest } = prev;
      return { ...rest, radiusKm: prev.radiusKm && prev.radiusKm > 0 ? prev.radiusKm : DEFAULT_RADIUS_KM };
    });
  };

  // Optimize layout based on display mode
  const isCompact = displayMode === "inline" || displayMode === "pip";

  // Only show booking panel in fullscreen or when there's booking activity
  const showBookingPanel = displayMode === "fullscreen" ||
                           widgetState?.lastReservation ||
                           (selectedVehicle && displayMode !== "inline");

  const radiusKm = filters.radiusKm && filters.radiusKm > 0 ? filters.radiusKm : DEFAULT_RADIUS_KM;
  const knownLatitude = typeof filters.latitude === "number" ? filters.latitude : null;
  const knownLongitude = typeof filters.longitude === "number" ? filters.longitude : null;

  // Add an accessible title when the widget is rendered inside a Radix Dialog host (e.g., ChatGPT app modal)
  useLayoutEffect(() => {
    const root = document.getElementById("root");
    const dialogEl = root?.closest('[role="dialog"]') as HTMLElement | null;
    if (!dialogEl) return;

    const titleId = dialogEl.getAttribute("aria-labelledby");
    if (!titleId || document.getElementById(titleId)) return;

    const hiddenTitle = document.createElement("h2");
    hiddenTitle.id = titleId;
    hiddenTitle.textContent = "MotoGPT vehicle search and booking";
    hiddenTitle.style.position = "absolute";
    hiddenTitle.style.width = "1px";
    hiddenTitle.style.height = "1px";
    hiddenTitle.style.padding = "0";
    hiddenTitle.style.margin = "-1px";
    hiddenTitle.style.overflow = "hidden";
    hiddenTitle.style.clip = "rect(0, 0, 0, 0)";
    hiddenTitle.style.whiteSpace = "nowrap";
    hiddenTitle.style.border = "0";

    dialogEl.prepend(hiddenTitle);
    return () => hiddenTitle.remove();
  }, []);

  const locationStatusText = (() => {
    if (locationStatus === "requesting") return "Requesting permission to use your location...";
    if (locationStatus === "granted" && userLocation) {
      const accuracyText = userLocation.accuracy ? ` (±${Math.round(userLocation.accuracy)}m)` : "";
      return `Using your current position${accuracyText} within ${Math.round(radiusKm)} km.`;
    }
    if (locationStatus === "denied") return "Permission denied. Use manual city/ZIP or retry sharing.";
    if (locationStatus === "unavailable") return "Location services are unavailable in this browser.";
    if (locationStatus === "error") return "We could not read your location. Try again or use a manual location.";
    return "Share your location to prioritize nearby bikes, or enter a city/ZIP.";
  })();

  return (
    <div className={`app-shell ${isCompact ? "compact" : ""}`}>
      <div className={`layout ${isCompact ? "single-column" : ""}`}>
        <section className="panel">
          <div className="panel-header">
            <h2>Available Vehicles</h2>
            {vehicles.length === 0 && (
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
                  <Button size="sm" color="primary" onClick={handleRefreshSearch} disabled={!window.openai?.callTool || isSearching}>
                    {isSearching ? "Searching..." : "Refresh results"}
                  </Button>
                </div>
              </div>
            )}
          </div>
          <div className="panel-body">
            <div className="location-card">
              <div className="location-copy">
                <div className="kicker">Location-aware search</div>
                <p>Share your location to sort bikes by proximity, or type a city/ZIP. We only use it for this search.</p>
                <div className={`location-status ${locationStatus}`}>
                  <span>{locationStatusText}</span>
                  {userLocation && (
                    <span className="pill">
                      {userLocation.latitude.toFixed(3)}, {userLocation.longitude.toFixed(3)}
                    </span>
                  )}
                  {!userLocation && knownLatitude != null && knownLongitude != null && (
                    <span className="pill">
                      {knownLatitude.toFixed(3)}, {knownLongitude.toFixed(3)}
                    </span>
                  )}
                </div>
              </div>
              <div className="location-actions">
                <div className="location-buttons">
                  <Button size="sm" color="primary" onClick={handleRequestLocation} disabled={locationStatus === "requesting"}>
                    {locationStatus === "requesting" ? "Requesting..." : "Use my location"}
                  </Button>
                  {userLocation && (
                    <Button size="sm" color="secondary" onClick={handleClearLocation}>
                      Clear
                    </Button>
                  )}
                </div>
                <div className="location-inputs">
                  <Input
                    placeholder="City or ZIP"
                    value={filters.location ?? ""}
                    onChange={(e) => setFilters((prev) => ({ ...prev, location: e.target.value || undefined }))}
                    size="sm"
                    aria-label="Manual location"
                  />
                  <Input
                    placeholder="Radius (km)"
                    inputMode="numeric"
                    size="sm"
                    value={radiusKm ? radiusKm.toString() : ""}
                    onChange={(e) => {
                      const next = Number(e.target.value);
                      setFilters((prev) => ({ ...prev, radiusKm: Number.isNaN(next) ? undefined : next }));
                    }}
                    aria-label="Radius in kilometers"
                  />
                  <Button size="sm" color="secondary" onClick={() => handleRefreshSearch()} disabled={!window.openai?.callTool}>
                    Refresh
                  </Button>
                </div>
              </div>
            </div>

            {isSearching ? (
              <div className="empty-state">
                <div className="empty-icon">⏳</div>
                <h3>Searching for vehicles...</h3>
                <p>Finding the best rides for you</p>
              </div>
            ) : vehicles.length === 0 ? (
              <div className="empty-state">
                <div className="empty-icon">🏍️</div>
                <h3>No results yet</h3>
                <p>Ask for vehicles in chat or click Refresh to load options.</p>
              </div>
            ) : (
              <div className="grid">
                {vehicles.map((vehicle) => (
                  <VehicleCard
                    key={vehicle.id}
                    vehicle={vehicle}
                    selected={vehicle.id === selectedVehicle?.id}
                    onSelect={handleSelectVehicle}
                    onBookNow={handleBookNow}
                  />
                ))}
              </div>
            )}
          </div>
        </section>

        {showBookingPanel && (
          <section className="panel panel-booking">
            <div className="panel-header">
              <div>
                <h2>Booking</h2>
                <p className="helper">
                  Select a vehicle and click "Book Now" to start your reservation.
                </p>
              </div>
            </div>
            <div className="panel-body">
            {error && (
              <div className="status-card error-card">
                <strong>Error</strong>
                <p className="small-note">{error}</p>
              </div>
            )}

            {widgetState?.lastReservation && (
              <div className="booking-confirmation">
                <div className="confirmation-icon">✓</div>
                <h3>Booking Confirmed!</h3>
                <ReservationSummary reservation={widgetState.lastReservation} />
              </div>
            )}

            {selectedVehicle && !widgetState?.lastReservation && (
              <div className="vehicle-preview">
                <h3>Selected Vehicle</h3>
                <div className="preview-card">
                  <div className="preview-image">
                    {selectedVehicle.imageUrl ? (
                      <img
                        src={selectedVehicle.imageUrl}
                        alt={`${selectedVehicle.year} ${selectedVehicle.make} ${selectedVehicle.model}`}
                        className="preview-img"
                      />
                    ) : (
                      <div className="preview-img-placeholder">
                        <ShimmerText>Loading...</ShimmerText>
                      </div>
                    )}
                  </div>
                  <div className="preview-details">
                    <p className="kicker">{selectedVehicle.category ?? "Motorcycle"}</p>
                    <h4>
                      {selectedVehicle.year} {selectedVehicle.make} {selectedVehicle.model}
                    </h4>
                    <div className="preview-meta">
                      <span>{formatMoney(selectedVehicle.dailyRate)}/day</span>
                      {selectedVehicle.location && <span> • {selectedVehicle.location}</span>}
                      {selectedVehicle.distanceKm != null && <span> • {formatDistance(selectedVehicle.distanceKm)}</span>}
                    </div>
                  </div>
                </div>
                <div className="instruction-card">
                  <p>Click "Book Now" on the vehicle card to start your reservation through ChatGPT.</p>
                </div>
              </div>
            )}

            {!selectedVehicle && !widgetState?.lastReservation && (
              <div className="empty-state">
                <div className="empty-icon">🏍️</div>
                <h3>No Vehicle Selected</h3>
                <p>Browse available vehicles on the left and click to select one.</p>
              </div>
            )}

            {status && (
              <div className="status-card info-card">
                <p>{status}</p>
              </div>
            )}
          </div>
        </section>
        )}
      </div>
    </div>
  );
}

const container = document.getElementById("root");
if (container) {
  const root = createRoot(container);
  root.render(<App />);
}
