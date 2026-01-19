export interface BlockOption {
  id: string;
  name: string;
  blockCode?: number;
  isActive?: boolean;
}

export interface DistrictOption {
  id: string;
  name: string;
  districtCode?: number;
  isActive?: boolean;
  blocks: BlockOption[];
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

export interface BlockPayload {
  blockCode: number;
  blockName: string;
  isActive: boolean;
}
