export interface CircleOption {
  id: string;
  name: string;
}

export interface TehsilOption {
  id: string;
  name: string;
  circles: CircleOption[];
}

export interface DistrictOption {
  id: string;
  name: string;
  tehsils: TehsilOption[];
}

export interface LocationHierarchy {
  stateId: number;
  stateCode: string;
  stateName: string;
  countryName: string;
  districts: DistrictOption[];
}
