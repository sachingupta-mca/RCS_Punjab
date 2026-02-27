import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';
import { map, shareReplay } from 'rxjs/operators';
import {
  DistrictOption,
  DivisionOption,
  BlockOption,
  CircleOption,
  FullLocationHierarchy,
  LocationHierarchy,
  UserLocationAssignmentRequest,
  UserLocationAssignmentResponse,
} from '../models/location.models';
import { environment } from '../../../environments/environment';

@Injectable({ providedIn: 'root' })
export class LocationService {
  private readonly http = inject(HttpClient);
  private readonly apiBase = environment.apiBaseUrl.replace(/\/$/, '');

  // ── Legacy flat hierarchy (State→District→Block) ─────────────────────────
  private readonly hierarchy$: Observable<LocationHierarchy> = this.http
    .get<LocationHierarchy>(`${this.apiBase}/locations/hierarchy/3`)
    .pipe(
      map((h) => this.normalizeLegacyHierarchy(h)),
      shareReplay({ bufferSize: 1, refCount: true }),
    );

  // ── Full hierarchy (State→Division→District→Block→Circle) ────────────────
  private readonly fullHierarchy$: Observable<FullLocationHierarchy> = this.http
    .get<FullLocationHierarchy>(`${this.apiBase}/locations/full-hierarchy/3`)
    .pipe(
      map((h) => this.normalizeFullHierarchy(h)),
      shareReplay({ bufferSize: 1, refCount: true }),
    );

  // ── Legacy API (kept for backward-compat) ────────────────────────────────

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
        const district = districts.find((d) => d.id === districtId);
        return district?.blocks ?? [];
      }),
    );
  }

  // ── Full hierarchy API ────────────────────────────────────────────────────

  getFullHierarchy(): Observable<FullLocationHierarchy> {
    return this.fullHierarchy$;
  }

  getDivisions(): Observable<DivisionOption[]> {
    return this.fullHierarchy$.pipe(map((h) => h.divisions ?? []));
  }

  /** Returns districts filtered by selected divisionIds (empty = all) */
  getDistrictsByDivisions(divisionIds: string[]): Observable<DistrictOption[]> {
    return this.getDivisions().pipe(
      map((divisions) => {
        if (divisionIds.length === 0) {
          return divisions.flatMap((d) => d.districts);
        }
        return divisions
          .filter((d) => divisionIds.includes(d.id))
          .flatMap((d) => d.districts);
      }),
    );
  }

  /** Returns blocks filtered by selected districtIds (empty = all in divisions) */
  getBlocksByDistricts(districtIds: string[]): Observable<BlockOption[]> {
    return this.getDivisions().pipe(
      map((divisions) => {
        const allDistricts = divisions.flatMap((d) => d.districts);
        const filtered = districtIds.length
          ? allDistricts.filter((d) => districtIds.includes(d.id))
          : allDistricts;
        return filtered.flatMap((d) => d.blocks);
      }),
    );
  }

  /** Returns circles filtered by selected blockIds (empty = all in districts) */
  getCirclesByBlocks(blockIds: string[]): Observable<CircleOption[]> {
    return this.getDivisions().pipe(
      map((divisions) => {
        const allBlocks = divisions
          .flatMap((d) => d.districts)
          .flatMap((d) => d.blocks);
        const filtered = blockIds.length
          ? allBlocks.filter((b) => blockIds.includes(b.id))
          : allBlocks;
        return filtered.flatMap((b) => b.circles);
      }),
    );
  }

  // ── User location assignment CRUD ────────────────────────────────────────

  getUserAssignments(
    userId: string,
  ): Observable<UserLocationAssignmentResponse> {
    return this.http.get<UserLocationAssignmentResponse>(
      `${this.apiBase}/users/${userId}/locations`,
    );
  }

  updateUserAssignments(
    userId: string,
    payload: UserLocationAssignmentRequest,
  ): Observable<UserLocationAssignmentResponse> {
    return this.http.put<UserLocationAssignmentResponse>(
      `${this.apiBase}/users/${userId}/locations`,
      payload,
    );
  }

  // ── Private normalizers ───────────────────────────────────────────────────

  private normalizeFullHierarchy(
    h: FullLocationHierarchy,
  ): FullLocationHierarchy {
    const mapBlock = (blk: any) => ({
      ...blk,
      id: String(blk.blockId ?? blk.id),
      name: blk.blockName ?? blk.name,
      circles: (blk.circles ?? []).map((c: any) => ({
        ...c,
        id: String(c.id),
      })),
    });

    const mapDistrict = (dist: any) => ({
      ...dist,
      id: String(dist.districtId ?? dist.id),
      name: dist.districtName ?? dist.name,
      blocks: (dist.blocks ?? []).map(mapBlock),
    });

    return {
      ...h,
      blocks: (h.blocks ?? []).map(mapBlock),
      districts: (h.districts ?? []).map(mapDistrict),
      divisions: (h.divisions ?? []).map((div) => ({
        ...div,
        id: String(div.id),
        districts: (div.districts ?? []).map(mapDistrict),
      })),
    } as any;
  }

  private normalizeLegacyHierarchy(h: LocationHierarchy): LocationHierarchy {
    return {
      ...h,
      districts: (h.districts ?? []).map((d) => ({
        ...d,
        id: this.ensureStr(d.id),
        blocks: (d.blocks ?? []).map((b) => ({
          ...b,
          id: this.ensureStr(b.id),
          circles: [],
        })),
      })),
    };
  }

  private ensureStr(value: unknown): string {
    if (value == null) return '';
    return String(value).trim();
  }
}
