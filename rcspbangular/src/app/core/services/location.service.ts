import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { map, shareReplay } from 'rxjs/operators';
import {
  DistrictOption,
  LocationHierarchy,
  BlockOption,
} from '../models/location.models';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class LocationService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.apiBaseUrl.replace(/\/$/, '');
  private readonly hierarchy$ = this.http
    .get<LocationHierarchy>(`${this.apiBase}/locations/hierarchy/PB`)
    .pipe(
      map((hierarchy) => this.normalizeHierarchy(hierarchy)),
      shareReplay({ bufferSize: 1, refCount: true }),
    );

  getPunjabHierarchy(): Observable<LocationHierarchy> {
    return this.hierarchy$;
  }

  getDistricts(): Observable<DistrictOption[]> {
    return this.getPunjabHierarchy().pipe(
      map((hierarchy) => hierarchy.districts ?? []),
    );
  }

  getBlocks(districtId: string): Observable<BlockOption[]> {
    return this.getDistricts().pipe(
      map((districts) => {
        const district = districts.find((entry) => entry.id === districtId);
        return district?.blocks ?? [];
      }),
    );
  }

  private normalizeHierarchy(hierarchy: LocationHierarchy): LocationHierarchy {
    const districts = (hierarchy.districts ?? []).map((district) =>
      this.normalizeDistrict(district),
    );
    return {
      ...hierarchy,
      districts,
    };
  }

  private normalizeDistrict(district: DistrictOption): DistrictOption {
    const blocks = (district.blocks ?? []).map((block) =>
      this.normalizeBlock(block),
    );
    return {
      ...district,
      id: this.ensureIdString(district.id),
      blocks,
    };
  }

  private normalizeBlock(block: BlockOption): BlockOption {
    return {
      ...block,
      id: this.ensureIdString(block.id),
    };
  }

  private ensureIdString(value: unknown): string {
    if (value === null || value === undefined) {
      return '';
    }
    return String(value).trim();
  }
}
