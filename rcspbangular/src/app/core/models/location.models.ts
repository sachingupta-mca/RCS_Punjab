// ── Flat options used for dropdowns ──────────────────────────────────────

export interface CircleOption {
  id: string;
  name: string;
  circleCode?: number;
  blockCode?: number;
  districtCode?: number;
  isActive?: boolean;
}

export interface BlockOption {
  id: string;
  name: string;
  blockCode?: number;
  districtCode?: number;
  isActive?: boolean;
  circles: CircleOption[];
}

export interface DistrictOption {
  id: string;
  name: string;
  districtCode?: number;
  divisionCode?: number;
  isActive?: boolean;
  blocks: BlockOption[];
}

export interface DivisionOption {
  id: string;
  name: string;
  divisionCode?: number;
  isActive?: boolean;
  districts: DistrictOption[];
}

// ── Legacy flat hierarchy (State→District→Block, still used by existing API) ─

export interface LocationHierarchy {
  stateId: number;
  stateCode: string;
  stateName: string;
  countryName: string;
  districts: DistrictOption[];
}

// ── Full hierarchy (State→Division→District→Block→Circle) ─────────────────

export interface FullLocationHierarchy {
  stateCode: number;
  stateName: string;
  countryName: string;
  divisions: DivisionOption[];
  districts: DistrictOption[];
  blocks: BlockOption[];
}

// ── Payloads ──────────────────────────────────────────────────────────────

/** Comma-separated codes stored directly in users table columns */
export interface UserLocationAssignmentRequest {
  stateCodes: string; // e.g. "3"
  divisionCodes: string; // e.g. "1,3"
  districtCodes: string; // e.g. "104,109"
  blockCodes: string; // e.g. "700"
  circleCodes: string; // e.g. "12"
}

export interface UserLocationAssignmentResponse {
  userId: string;
  stateCodes: string;
  divisionCodes: string;
  districtCodes: string;
  blockCodes: string;
  circleCodes: string;
}

export interface DistrictPayload {
  districtCode: number;
  districtName: string;
  isActive: boolean;
}

export interface BlockPayload {
  blockCode: number;
  blockName: string;
  isActive: boolean;
}
