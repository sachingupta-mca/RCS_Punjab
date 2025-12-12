export interface CircleOption {
  id: string;
  name: string;
  circleCode?: string;
  isActive?: boolean;
}

export interface TehsilOption {
  id: string;
  name: string;
  tehsilCode?: number;
  isActive?: boolean;
  circles: CircleOption[];
}

export interface DistrictOption {
  id: string;
  name: string;
  districtCode?: number;
  isActive?: boolean;
  tehsils: TehsilOption[];
}

export interface LocationHierarchy {
  stateId: number;
  stateCode: string;
  stateName: string;
  countryName: string;
  districts: DistrictOption[];
}

export interface DistrictPayload {
  districtCode: number;
  districtName: string;
  isActive: boolean;
}

export interface TehsilPayload {
  tehsilCode: number;
  tehsilName: string;
  isActive: boolean;
}

export interface CirclePayload {
  circleCode: string;
  circleName: string;
  isActive: boolean;
}
