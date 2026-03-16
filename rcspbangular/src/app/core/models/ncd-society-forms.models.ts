/**
 * NCD Society-Specific Form Type Definitions
 * Based on: API_document_for_NCD_RCS_Integration_08082025.docx (v1.5)
 *           Doc1/Doc2 Schema Upgradation (Nov 2025)
 *
 * Usage:
 *   Each society type has its own strongly-typed interface.
 *   On Step 2 of the registration form, the UI renders the matching
 *   form based on the `societyTypeCode` selected in Step 1.
 *   The form data is submitted to POST /api/ApplicationRegistration/society-form-data
 *   with `formData` containing the typed object below.
 */

// ─── Common base fields shared across most sector tables ─────────────────────
export interface NcdSocietyBase {
  has_building?: 0 | 1;
  building_type?: number; // 1=Own 2=Rented 3=Rent-Free 4=Leased 5=Govt-Provided
  authorised_share?: number;
  paid_up_members?: number;
  paid_up_government_bodies?: number;
  paid_up_total?: number;
  annual_turn_over?: number;
  // Added Nov 2025 schema update:
  total_deposit?: number;
  pack_total_outstanding_loan?: number;
  paid_up_share_date?: string; // ISO date
}

// ─── NCD Sector Codes (Punjab maps to these) ─────────────────────────────────
export const NcdSectorCode = {
  PACS: 1,
  DAIRY: 2,
  FISHERY: 3,
  AGRICULTURE: 4,
  PROCESSING: 5,
  BEE: 6,
  CONSUMER: 7,
  CREDIT_THRIFT: 8,
  EDUCATION: 9,
  FSS: 10,
  HANDICRAFT: 11,
  HANDLOOM: 12,
  HOUSING: 13,
  JUTE: 14,
  LABOUR: 15,
  LAMPS: 16,
  LIVESTOCK: 17,
  MARKETING: 18,
  MISCELLANEOUS: 19,
  MULTI: 20,
  SERICULTURE: 21,
  SOCIAL: 22,
  SUGAR: 23,
  TOURISM: 24,
  TRANSPORT: 25,
  TRIBAL: 26,
  UCB: 27,
  WOCOOP: 28,
  KHADI_GRAM: 29,
} as const;

export type NcdSectorCodeType =
  (typeof NcdSectorCode)[keyof typeof NcdSectorCode];

// ─────────────────────────────────────────────────────────────────────────────
// 1. PACS – Primary Agricultural Credit Society
//    Table: cooperative_registration_pacs
// ─────────────────────────────────────────────────────────────────────────────
export interface PacsFormData extends NcdSocietyBase {
  has_land?: 0 | 1;
  land_owned?: number; // acres
  land_leased?: number;
  land_allotted?: number;
  // Credit / Loans
  pack_total_outstanding_loan?: number;
  pack_revenue_non_credit?: number;
  // Services
  is_pest_dist?: 0 | 1;
  pest_qty_mt?: number;
  is_fertilizer_centre?: 0 | 1;
  fertilizer_qty_mt?: number;
  is_pmksk?: 0 | 1;
  is_seed_dist?: 0 | 1;
  seed_qty_mt?: number;
  is_procurement?: 0 | 1;
  procurement_qty_mt?: number;
  is_custom_hire_centre?: 0 | 1;
  custom_hire_equipment?: string;
  is_dry_storage?: 0 | 1;
  dry_storage_capicity?: number; // in MT (also used in changes_in_schema)
  is_world_grain_storage?: 0 | 1;
  world_grain_cap_mt?: number;
  is_cold_storage?: 0 | 1;
  cold_storage_capicity?: number; // in MT (also used in changes_in_schema)
  is_milk_collection?: 0 | 1;
  milk_per_day_litres?: number;
  milk_capicity_unit?: string; // Added in changes_in_schema
  is_fishery_activities?: 0 | 1;
  pack_annual_fish_catch?: number; // Added in changes_in_schema (decimal)
  is_food_processing?: 0 | 1;
  food_processing_details?: string;
  is_csc?: 0 | 1;
  csc_revenue_per_month?: number;
  is_fpo?: 0 | 1;
  is_lpg?: 0 | 1;
  is_petrol_diesel?: 0 | 1;
  is_retail_petrol?: 0 | 1;
  is_pmbjp?: 0 | 1;
  pmbjp_monthly_revenue?: number;
  is_pm_kusum?: 0 | 1;
  is_bank_mitra?: 0 | 1;
  bank_mitra_details?: string;
  is_micro_atm?: 0 | 1;
  micro_atm_details?: string;
  lgs_capacity?: number; // Added in changes_in_schema
  authorised_share?: number;
  paid_up_share?: number; // Added Nov 2025
}

// ─────────────────────────────────────────────────────────────────────────────
// 2. DAIRY
//    Table: cooperative_registration_dairy
// ─────────────────────────────────────────────────────────────────────────────
export interface DairyFormData extends NcdSocietyBase {
  milk_collection?: 0 | 1;
  credit_facility?: 0 | 1;
  credit_provided?: number; // Updated to decimal in changes_in_schema
  milk_collection_unit?: 0 | 1;
  milk_collection_capicity?: number;
  transport_milk?: 0 | 1;
  bulk_milk_unit?: 0 | 1;
  milk_testing?: 0 | 1;
  processing?: 0 | 1;
  other_facility?: string; // Updated to text in changes_in_schema
  is_bank_mitra?: 0 | 1;
  bank_mitra_details?: string;
  is_micro_atm?: 0 | 1;
  micro_atm_details?: string;
  paid_up_share?: number; // Added Nov 2025
}

// ─────────────────────────────────────────────────────────────────────────────
// 3. FISHERY
//    Table: cooperative_registration_fishery
// ─────────────────────────────────────────────────────────────────────────────
export interface FisheryFormData extends NcdSocietyBase {
  type_fish?: number;
  has_land?: 0 | 1;
  individual_member?: number;
  institutional_member?: number;
  total_members?: number;
  annual_fish_catch?: number; // Updated to decimal in changes_in_schema
  total_credit_provided?: number; // Updated to decimal in changes_in_schema
  fish_processing?: 0 | 1;
  ice_plant?: 0 | 1;
  cold_storage?: 0 | 1;
  pack_annual_fish_catch?: number;
  pack_revenue_non_credit?: number;
  paid_up_share?: number;
}

// ─────────────────────────────────────────────────────────────────────────────
// 4. AGRICULTURE & Allied
//    Table: cooperative_registrations_agriculture
// ─────────────────────────────────────────────────────────────────────────────
export interface AgricultureFormData extends NcdSocietyBase {
  type_society?: number;
  farming_mech?: string; // Added in changes_in_schema (varchar)
  irrigation_means?: string; // Added in changes_in_schema (varchar)
  has_land?: 0 | 1;
  land_owned?: number;
  land_leased?: number;
  land_allotted?: number;
}

// ─────────────────────────────────────────────────────────────────────────────
// 5. AGRO PROCESSING / INDUSTRIAL
//    Table: cooperative_registrations_processing
// ─────────────────────────────────────────────────────────────────────────────
export interface ProcessingFormData extends NcdSocietyBase {
  has_land?: 0 | 1;
  individual_member?: number;
  institutional_member?: number;
  total_members?: number;
  type_raw?: string;
  common_work_place?: 0 | 1;
  workplace_operate?: number;
  is_work_by_member?: 0 | 1;
  is_training_provide?: 0 | 1;
  is_raw_provide?: 0 | 1;
  is_raw_easy_avail?: 0 | 1;
  is_waste_generate?: 0 | 1;
  is_waste_facility?: 0 | 1;
  is_product_sale_out?: 0 | 1;
  facilities?: string;
}

// ─────────────────────────────────────────────────────────────────────────────
// 6. BEE FARMING
//    Table: cooperative_registrations_bee
// ─────────────────────────────────────────────────────────────────────────────
export interface BeeFormData extends NcdSocietyBase {
  has_land?: 0 | 1;
  individual_member?: number;
  institutional_member?: number;
  total_members?: number;
  type_product?: string; // Added in changes_in_schema (varchar)
  common_work_place?: 0 | 1;
  workplace_operate?: number;
  is_work_by_member?: 0 | 1;
  is_training_provide?: 0 | 1;
  is_raw_provide?: 0 | 1;
  is_raw_easy_avail?: 0 | 1;
  is_waste_generate?: 0 | 1;
  is_waste_facility?: 0 | 1;
  is_operate_retail?: 0 | 1;
  no_of_retail?: number;
  facilities?: string; // Added in changes_in_schema (varchar)
}

// ─────────────────────────────────────────────────────────────────────────────
// 7. CONSUMER
//    Table: cooperative_registrations_consumer
// ─────────────────────────────────────────────────────────────────────────────
export interface ConsumerFormData extends NcdSocietyBase {
  individual_member?: number;
  institutional_member?: number;
  total_members?: number;
  is_operate_retail?: 0 | 1;
  no_of_retail?: number;
  facilities?: string; // Added in changes_in_schema
}

// ─────────────────────────────────────────────────────────────────────────────
// 8. CREDIT & THRIFT
//    Table: cooperative_registrations_credit_thrift
// ─────────────────────────────────────────────────────────────────────────────
export interface CreditThriftFormData extends NcdSocietyBase {
  type_society?: number;
  individual_member?: number;
  institutional_member?: number;
  total_members?: number;
  credit_provided?: number;
  annual_expenses?: number;
  loan_outstanding?: number;
  is_bank_mitra?: 0 | 1;
  bank_mitra_details?: string;
  is_micro_atm?: 0 | 1;
  micro_atm_details?: string;
  facilities?: string; // Added in changes_in_schema
  paid_up_share_date?: string;
}

// ─────────────────────────────────────────────────────────────────────────────
// 9. EDUCATIONAL & TRAINING
//    Table: cooperative_registrations_education
// ─────────────────────────────────────────────────────────────────────────────
export interface EducationFormData extends NcdSocietyBase {
  type_society?: number;
  has_land?: 0 | 1;
  individual_member?: number;
  institutional_member?: number;
  level_of_edu?: number;
  duration_of_course?: number;
  level_and_duration_of_course?: string;
  course_in_audit?: number;
  stu_in_audit?: number;
  training_course_in_audit?: number;
  participants_in_audit?: number;
  course_international_participant?: 0 | 1;
  no_of_training_course?: number;
  attended_training?: number;
  society_recruit?: 0 | 1;
  no_regular_faculty?: number;
  no_other_faculty?: number; // Updated type in changes_in_schema (int instead of double)
  facilities?: string; // Added in changes_in_schema (varchar)
}

// ─────────────────────────────────────────────────────────────────────────────
// 10. FSS / LAMPS (same as PACS schema)
// ─────────────────────────────────────────────────────────────────────────────
export type FssFormData = PacsFormData;
export type LampsFormData = PacsFormData;

// ─────────────────────────────────────────────────────────────────────────────
// 11. HANDICRAFT
//    Table: cooperative_registrations_handicraft
// ─────────────────────────────────────────────────────────────────────────────
export interface HandicraftFormData extends NcdSocietyBase {
  individual_member?: number;
  institutional_member?: number;
  total_members?: number;
  type_raw?: string;
  type_produce?: string;
  common_work_place?: 0 | 1;
  workplace_operate?: number;
  is_work_by_member?: 0 | 1;
  is_training_provide?: 0 | 1;
  is_raw_provide?: 0 | 1;
  is_raw_easy_avail?: 0 | 1;
  is_waste_generate?: 0 | 1;
  is_waste_facility?: 0 | 1;
  is_operate_retail?: 0 | 1;
  no_of_retail?: number;
  is_product_sale_out?: 0 | 1;
  facilities?: string;
}

// ─────────────────────────────────────────────────────────────────────────────
// 12. HANDLOOM / KHADI GRAM
//    Table: cooperative_registrations_handloom / cooperative_registrations_khadi_gram
// ─────────────────────────────────────────────────────────────────────────────
export interface HandloomFormData extends NcdSocietyBase {
  power_loom_type?: string;
  hand_loom_type?: string;
  hand_loom_other_type?: string;
  no_of_loom?: number;
  raw_product_taken?: 0 | 1;
  raw_material_available?: 0 | 1;
  waste_generate?: 0 | 1;
  waste_available?: 0 | 1;
  operate_retail?: 0 | 1;
  no_of_retail?: number;
  product_sale_out?: 0 | 1;
  operated_member_themself?: 0 | 1;
  is_user_work_divide?: 0 | 1;
  type_of_activities_khadi_gram?: string; // Added for Khadi Gram in changes_in_schema
  do_you_want_to_enter_type_products_produced?: 0 | 1;
  fswm_comp?: 0 | 1;
}
export type KhadiGramFormData = HandloomFormData;

// ─────────────────────────────────────────────────────────────────────────────
// 13. HOUSING
//    Table: cooperative_registrations_housing
// ─────────────────────────────────────────────────────────────────────────────
export interface HousingFormData extends NcdSocietyBase {
  type_society?: number;
  has_land?: 0 | 1;
  annual_expenses?: number;
  loan_facilities?: 0 | 1;
  number_of_houses_audit_year?: number;
  number_of_houses_during_year?: number;
  number_of_houses_construction?: number;
  facilities?: number;
}

// ─────────────────────────────────────────────────────────────────────────────
// 14. JUTE & COIR
//    Table: cooperative_registrations_jute
// ─────────────────────────────────────────────────────────────────────────────
export interface JuteFormData extends NcdSocietyBase {
  type_raw?: string; // Updated to varchar in changes_in_schema
  type_produce?: string; // Updated to varchar in changes_in_schema
  common_work_place?: 0 | 1;
  workplace_operate?: number;
  is_work_by_member?: 0 | 1;
  is_training_provide?: 0 | 1;
  is_raw_provide?: 0 | 1;
  is_raw_easy_avail?: 0 | 1;
  is_waste_generate?: 0 | 1;
  is_waste_facility?: 0 | 1;
  is_operate_retail?: 0 | 1;
  no_of_retail?: number;
  is_product_sale_out?: 0 | 1;
  facilities?: number;
  paid_up_share?: number;
}

// ─────────────────────────────────────────────────────────────────────────────
// 15. LABOUR
//    Table: cooperative_registrations_labour
// ─────────────────────────────────────────────────────────────────────────────
export interface LabourFormData extends NcdSocietyBase {
  type_society?: number;
  annual_expenses?: number;
  work_allot_state_dist_federation?: 0 | 1;
  work_guide_state_dist_federation?: 0 | 1;
  concession_state_gov?: 0 | 1;
  concession_centre_gov?: 0 | 1;
  facilities?: number;
}

// ─────────────────────────────────────────────────────────────────────────────
// 16. LIVESTOCK & POULTRY
//    Table: cooperative_registrations_livestock
// ─────────────────────────────────────────────────────────────────────────────
export interface LivestockFormData extends NcdSocietyBase {
  type_society?: string; // Added in changes_in_schema (varchar)
  type_produce?: string; // Added in changes_in_schema (varchar)
  individual_member?: number;
  institutional_member?: number;
  total_members?: number;
  facilities?: string; // Added in changes_in_schema (varchar)
  paid_up_share?: number;
}

// ─────────────────────────────────────────────────────────────────────────────
// 17. MARKETING
//    Table: cooperative_registrations_marketing
// ─────────────────────────────────────────────────────────────────────────────
export interface MarketingFormData extends NcdSocietyBase {
  has_land?: 0 | 1;
  has_warehouses?: 0 | 1;
  capacity_warehouses?: number;
  facilities?: string; // Added in changes_in_schema
}

// ─────────────────────────────────────────────────────────────────────────────
// 18. MISCELLANEOUS (including CMISCELLANEOUS)
//    Table: cooperative_registrations_miscellaneous / cmiscellaneous
// ─────────────────────────────────────────────────────────────────────────────
export interface MiscellaneousFormData extends NcdSocietyBase {
  has_land?: 0 | 1;
  facilities?: string; // Added in changes_in_schema
  paid_up_share_date?: string; // Added for cmiscellaneous in Nov 2025
}

// ─────────────────────────────────────────────────────────────────────────────
// 19. MULTIPURPOSE
//    Table: cooperative_registrations_multi
// ─────────────────────────────────────────────────────────────────────────────
export interface MultiFormData extends NcdSocietyBase {
  sec_activity?: string; // Added in changes_in_schema (varchar)
  facilities?: string; // Added in changes_in_schema (varchar)
  has_storage?: 0 | 1;
  storage_capacity?: number;
  is_operate_retail?: 0 | 1;
  no_of_retail?: number;
}

// ─────────────────────────────────────────────────────────────────────────────
// 20. SERICULTURE
//    Table: cooperative_registrations_sericulture
// ─────────────────────────────────────────────────────────────────────────────
export interface SericultureFormData extends NcdSocietyBase {
  type_society?: string; // Added in changes_in_schema (varchar)
  common_work_place?: 0 | 1;
  no_rear_house?: number;
  is_work_by_member?: 0 | 1;
  is_training_provide?: 0 | 1;
  is_rear_appliance?: 0 | 1;
  is_mulberry_easy_available?: 0 | 1;
  is_cleaning_facility_cocoon?: 0 | 1;
  is_spinning_weav?: 0 | 1;
  is_waste_facility?: 0 | 1;
  is_operate_retail?: 0 | 1;
  no_of_retail?: number;
  facilities?: string; // Added in changes_in_schema (varchar)
}

// ─────────────────────────────────────────────────────────────────────────────
// 21. SOCIAL WELFARE & CULTURAL
//    Table: cooperative_registrations_social
// ─────────────────────────────────────────────────────────────────────────────
export interface SocialFormData extends NcdSocietyBase {
  type_society?: string; // varchar in changes_in_schema
  type_social_culture_activity?: string;
  has_common?: 0 | 1;
  is_operate_by_member?: 0 | 1;
  guidance_by_member?: 0 | 1;
  is_operate_vehicle?: 0 | 1;
  no_of_vehicle?: number;
  facilities?: string; // Added in changes_in_schema
}

// ─────────────────────────────────────────────────────────────────────────────
// 22. SUGAR MILLS
//    Table: cooperative_registrations_sugar
// ─────────────────────────────────────────────────────────────────────────────
export interface SugarFormData extends NcdSocietyBase {
  suger_mills_no?: number;
  build_up_area?: number;
  open_land_area?: number;
  total_area?: number;
  liecensed_capicity?: number;
  installed_capicity?: number;
  crushing_period_start?: string; // ISO date
  crushing_period_end?: string;
  product_produced?: string;
  retail_shops?: 0 | 1;
  retail_shops_no?: number;
  sugercane_input_provided?: 0 | 1;
  loan_facility?: 0 | 1;
  waste_management?: 0 | 1;
  central_government_benefits?: 0 | 1;
  state_government_benefits?: 0 | 1;
}

// ─────────────────────────────────────────────────────────────────────────────
// 23. TOURISM
//    Table: cooperative_registrations_tourism
// ─────────────────────────────────────────────────────────────────────────────
export interface TourismFormData extends NcdSocietyBase {
  type_society?: number;
  pool_resource?: 0 | 1;
  any_resource_taken?: 0 | 1;
  is_right_vested?: 0 | 1;
  facilities?: string; // Added in changes_in_schema
}

// ─────────────────────────────────────────────────────────────────────────────
// 24. TRANSPORT
//    Table: cooperative_registrations_transport
// ─────────────────────────────────────────────────────────────────────────────
export interface TransportFormData extends NcdSocietyBase {
  type_society?: number;
  type_owner?: number;
  bus_type_detail?: number;
  truck_type_detail?: number;
  other_type_detail?: number;
  no_passenger_vehicle?: number;
  no_member_travel?: number;
  no_freight_vehicle?: number;
  quantity_good_transport?: number;
  member_themself?: 0 | 1;
  is_user_transport_facility?: 0 | 1;
}

// ─────────────────────────────────────────────────────────────────────────────
// 25. TRIBAL SC/ST
//    Table: cooperative_registrations_tribal
// ─────────────────────────────────────────────────────────────────────────────
export interface TribalFormData extends NcdSocietyBase {
  type_society?: number;
  state_district_federation?: 0 | 1;
  society_provide_raw_material?: 0 | 1;
  facilities?: string; // Added in changes_in_schema
}

// ─────────────────────────────────────────────────────────────────────────────
// 26. UCB – Urban Co-operative Bank
//    Table: cooperative_registrations_ucb
// ─────────────────────────────────────────────────────────────────────────────
export interface UcbFormData extends NcdSocietyBase {
  ucb_branch?: number;
  has_nafcub?: 0 | 1;
  annual_income?: number;
  annual_ucb_expenditr?: number;
  asset_ucb?: number;
  liability_ucb?: number;
  loan_outstanding?: number;
  is_gov_scheme_implemented?: 0 | 1;
  is_computerized?: 0 | 1;
  no_computer_working?: number;
  have_ifsc?: 0 | 1;
  have_corebanking?: 0 | 1;
  have_doorstepservice?: 0 | 1;
  is_aeps?: 0 | 1;
  offer_debitcard?: 0 | 1;
  have_internetbanking?: 0 | 1;
  offer_creditcard?: 0 | 1;
  cibil_membership?: 0 | 1;
  conducting_gab?: 0 | 1;
  cgtmsemli_member?: 0 | 1;
  is_saf_to_cust?: 0 | 1;
  networth?: number;
  fswm_comp?: 0 | 1;
}

// ─────────────────────────────────────────────────────────────────────────────
// 27. WOCOOP – Women Welfare Cooperative
//    Table: cooperative_registrations_wocoop
// ─────────────────────────────────────────────────────────────────────────────
export interface WocoopFormData extends NcdSocietyBase {
  type_society?: number;
  is_raw_material_taken?: 0 | 1;
  facilities?: string; // Added in changes_in_schema
  wocoop_facilities?: string; // State-specific
}

// ─────────────────────────────────────────────────────────────────────────────
// Union type – the actual `formData` payload for Step 2
// ─────────────────────────────────────────────────────────────────────────────
export type NcdSocietyFormData =
  | PacsFormData
  | DairyFormData
  | FisheryFormData
  | AgricultureFormData
  | ProcessingFormData
  | BeeFormData
  | ConsumerFormData
  | CreditThriftFormData
  | EducationFormData
  | FssFormData
  | HandicraftFormData
  | HandloomFormData
  | HousingFormData
  | JuteFormData
  | LabourFormData
  | LampsFormData
  | LivestockFormData
  | MarketingFormData
  | MiscellaneousFormData
  | MultiFormData
  | SericultureFormData
  | SocialFormData
  | SugarFormData
  | TourismFormData
  | TransportFormData
  | TribalFormData
  | UcbFormData
  | WocoopFormData
  | KhadiGramFormData;

/**
 * Map from NCD sector code to Punjab society type display name.
 * Source: API_document_for_NCD_RCS_Integration_08082025.docx
 */
export const NCD_SECTOR_LABELS: Record<number, string> = {
  1: 'Primary Agricultural Credit Society (PACS)',
  2: 'Dairy Cooperative',
  3: 'Fishery Cooperative',
  4: 'Agriculture & Allied Cooperative',
  5: 'Agro Processing / Industrial Cooperative',
  6: 'Bee Farming Cooperative',
  7: 'Consumer Cooperative',
  8: 'Credit & Thrift Society',
  9: 'Educational & Training Cooperative',
  10: 'Farmers Service Societies (FSS)',
  11: 'Handicraft Cooperative',
  12: 'Handloom Textile & Weavers Cooperative',
  13: 'Housing Cooperative Society',
  14: 'Jute and Coir Cooperative',
  15: 'Labour Cooperative',
  16: 'Large Area Multipurpose Society (LAMPS)',
  17: 'Livestock & Poultry Cooperative',
  18: 'Marketing Cooperative',
  19: 'Miscellaneous Non-Credit Cooperative',
  20: 'Multipurpose Cooperative',
  21: 'Sericulture Cooperative',
  22: 'Social Welfare & Cultural Cooperative',
  23: 'Sugar Mills Cooperative',
  24: 'Tourism Cooperative',
  25: 'Transport Cooperative',
  26: 'Tribal SC/ST Cooperative',
  27: 'Urban Cooperative Bank (UCB)',
  28: 'Women Welfare Cooperative (WOCOOP)',
  29: 'Khadi Gram Cooperative',
};
