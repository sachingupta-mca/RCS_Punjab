
import { NcdSectorCode } from './ncd-society-forms.models';

export interface FormFieldConfig {
  key: string;
  label: string;
  type: 'text' | 'number' | 'boolean' | 'date' | 'select';
  options?: { value: string | number; label: string }[];
}

export const SOCIETY_BASE_FIELDS: FormFieldConfig[] = [
  {
    "key": "has_building",
    "label": "Has Office Building?",
    "type": "boolean"
  },
  {
    "key": "building_type",
    "label": "Building Type",
    "type": "select",
    "options": [
      {
        "value": 1,
        "label": "Own Building"
      },
      {
        "value": 2,
        "label": "Rented"
      },
      {
        "value": 3,
        "label": "Rent-Free"
      },
      {
        "value": 4,
        "label": "Leased"
      },
      {
        "value": 5,
        "label": "Govt. Provided"
      }
    ]
  },
  {
    "key": "authorised_share",
    "label": "Authorised Share Capital (\u20b9)",
    "type": "number"
  },
  {
    "key": "paid_up_members",
    "label": "Paid-up Share \u2013 Members (\u20b9)",
    "type": "number"
  },
  {
    "key": "paid_up_government_bodies",
    "label": "Paid-up Share \u2013 Govt / Bodies (\u20b9)",
    "type": "number"
  },
  {
    "key": "paid_up_total",
    "label": "Paid-up Total (\u20b9)",
    "type": "number"
  },
  {
    "key": "annual_turn_over",
    "label": "Annual Turnover (\u20b9)",
    "type": "number"
  },
  {
    "key": "total_deposit",
    "label": "Total Deposit (\u20b9)",
    "type": "number"
  },
  {
    "key": "pack_total_outstanding_loan",
    "label": "Total Outstanding Loan (\u20b9)",
    "type": "number"
  },
  {
    "key": "paid_up_share_date",
    "label": "Paid-up Share Date",
    "type": "date"
  }
];

export const SOCIETY_DYNAMIC_FIELDS: Record<number, FormFieldConfig[]> = {
  "1": [
    {
      "key": "has_land",
      "label": "Has Land",
      "type": "boolean"
    },
    {
      "key": "land_owned",
      "label": "Land Owned",
      "type": "number"
    },
    {
      "key": "land_leased",
      "label": "Land Leased",
      "type": "number"
    },
    {
      "key": "land_allotted",
      "label": "Land Allotted",
      "type": "number"
    },
    {
      "key": "pack_total_outstanding_loan",
      "label": "Pack Total Outstanding Loan",
      "type": "number"
    },
    {
      "key": "pack_revenue_non_credit",
      "label": "Pack Revenue Non Credit",
      "type": "number"
    },
    {
      "key": "is_pest_dist",
      "label": "Is Pest Dist",
      "type": "boolean"
    },
    {
      "key": "pest_qty_mt",
      "label": "Pest Qty Mt",
      "type": "number"
    },
    {
      "key": "is_fertilizer_centre",
      "label": "Is Fertilizer Centre",
      "type": "boolean"
    },
    {
      "key": "fertilizer_qty_mt",
      "label": "Fertilizer Qty Mt",
      "type": "number"
    },
    {
      "key": "is_pmksk",
      "label": "Is Pmksk",
      "type": "boolean"
    },
    {
      "key": "is_seed_dist",
      "label": "Is Seed Dist",
      "type": "boolean"
    },
    {
      "key": "seed_qty_mt",
      "label": "Seed Qty Mt",
      "type": "number"
    },
    {
      "key": "is_procurement",
      "label": "Is Procurement",
      "type": "boolean"
    },
    {
      "key": "procurement_qty_mt",
      "label": "Procurement Qty Mt",
      "type": "number"
    },
    {
      "key": "is_custom_hire_centre",
      "label": "Is Custom Hire Centre",
      "type": "boolean"
    },
    {
      "key": "custom_hire_equipment",
      "label": "Custom Hire Equipment",
      "type": "text"
    },
    {
      "key": "is_dry_storage",
      "label": "Is Dry Storage",
      "type": "boolean"
    },
    {
      "key": "dry_storage_capicity",
      "label": "Dry Storage Capicity",
      "type": "number"
    },
    {
      "key": "is_world_grain_storage",
      "label": "Is World Grain Storage",
      "type": "boolean"
    },
    {
      "key": "world_grain_cap_mt",
      "label": "World Grain Cap Mt",
      "type": "number"
    },
    {
      "key": "is_cold_storage",
      "label": "Is Cold Storage",
      "type": "boolean"
    },
    {
      "key": "cold_storage_capicity",
      "label": "Cold Storage Capicity",
      "type": "number"
    },
    {
      "key": "is_milk_collection",
      "label": "Is Milk Collection",
      "type": "boolean"
    },
    {
      "key": "milk_per_day_litres",
      "label": "Milk Per Day Litres",
      "type": "number"
    },
    {
      "key": "milk_capicity_unit",
      "label": "Milk Capicity Unit",
      "type": "text"
    },
    {
      "key": "is_fishery_activities",
      "label": "Is Fishery Activities",
      "type": "boolean"
    },
    {
      "key": "pack_annual_fish_catch",
      "label": "Pack Annual Fish Catch",
      "type": "number"
    },
    {
      "key": "is_food_processing",
      "label": "Is Food Processing",
      "type": "boolean"
    },
    {
      "key": "food_processing_details",
      "label": "Food Processing Details",
      "type": "text"
    },
    {
      "key": "is_csc",
      "label": "Is Csc",
      "type": "boolean"
    },
    {
      "key": "csc_revenue_per_month",
      "label": "Csc Revenue Per Month",
      "type": "number"
    },
    {
      "key": "is_fpo",
      "label": "Is Fpo",
      "type": "boolean"
    },
    {
      "key": "is_lpg",
      "label": "Is Lpg",
      "type": "boolean"
    },
    {
      "key": "is_petrol_diesel",
      "label": "Is Petrol Diesel",
      "type": "boolean"
    },
    {
      "key": "is_retail_petrol",
      "label": "Is Retail Petrol",
      "type": "boolean"
    },
    {
      "key": "is_pmbjp",
      "label": "Is Pmbjp",
      "type": "boolean"
    },
    {
      "key": "pmbjp_monthly_revenue",
      "label": "Pmbjp Monthly Revenue",
      "type": "number"
    },
    {
      "key": "is_pm_kusum",
      "label": "Is Pm Kusum",
      "type": "boolean"
    },
    {
      "key": "is_bank_mitra",
      "label": "Is Bank Mitra",
      "type": "boolean"
    },
    {
      "key": "bank_mitra_details",
      "label": "Bank Mitra Details",
      "type": "text"
    },
    {
      "key": "is_micro_atm",
      "label": "Is Micro Atm",
      "type": "boolean"
    },
    {
      "key": "micro_atm_details",
      "label": "Micro Atm Details",
      "type": "text"
    },
    {
      "key": "lgs_capacity",
      "label": "Lgs Capacity",
      "type": "number"
    },
    {
      "key": "authorised_share",
      "label": "Authorised Share",
      "type": "number"
    },
    {
      "key": "paid_up_share",
      "label": "Paid Up Share",
      "type": "number"
    }
  ],
  "2": [
    {
      "key": "milk_collection",
      "label": "Milk Collection",
      "type": "boolean"
    },
    {
      "key": "credit_facility",
      "label": "Credit Facility",
      "type": "boolean"
    },
    {
      "key": "credit_provided",
      "label": "Credit Provided",
      "type": "number"
    },
    {
      "key": "milk_collection_unit",
      "label": "Milk Collection Unit",
      "type": "boolean"
    },
    {
      "key": "milk_collection_capicity",
      "label": "Milk Collection Capicity",
      "type": "number"
    },
    {
      "key": "transport_milk",
      "label": "Transport Milk",
      "type": "boolean"
    },
    {
      "key": "bulk_milk_unit",
      "label": "Bulk Milk Unit",
      "type": "boolean"
    },
    {
      "key": "milk_testing",
      "label": "Milk Testing",
      "type": "boolean"
    },
    {
      "key": "processing",
      "label": "Processing",
      "type": "boolean"
    },
    {
      "key": "other_facility",
      "label": "Other Facility",
      "type": "text"
    },
    {
      "key": "is_bank_mitra",
      "label": "Is Bank Mitra",
      "type": "boolean"
    },
    {
      "key": "bank_mitra_details",
      "label": "Bank Mitra Details",
      "type": "text"
    },
    {
      "key": "is_micro_atm",
      "label": "Is Micro Atm",
      "type": "boolean"
    },
    {
      "key": "micro_atm_details",
      "label": "Micro Atm Details",
      "type": "text"
    },
    {
      "key": "paid_up_share",
      "label": "Paid Up Share",
      "type": "number"
    }
  ],
  "3": [
    {
      "key": "type_fish",
      "label": "Type Fish",
      "type": "number"
    },
    {
      "key": "has_land",
      "label": "Has Land",
      "type": "boolean"
    },
    {
      "key": "individual_member",
      "label": "Individual Member",
      "type": "number"
    },
    {
      "key": "institutional_member",
      "label": "Institutional Member",
      "type": "number"
    },
    {
      "key": "total_members",
      "label": "Total Members",
      "type": "number"
    },
    {
      "key": "annual_fish_catch",
      "label": "Annual Fish Catch",
      "type": "number"
    },
    {
      "key": "total_credit_provided",
      "label": "Total Credit Provided",
      "type": "number"
    },
    {
      "key": "fish_processing",
      "label": "Fish Processing",
      "type": "boolean"
    },
    {
      "key": "ice_plant",
      "label": "Ice Plant",
      "type": "boolean"
    },
    {
      "key": "cold_storage",
      "label": "Cold Storage",
      "type": "boolean"
    },
    {
      "key": "pack_annual_fish_catch",
      "label": "Pack Annual Fish Catch",
      "type": "number"
    },
    {
      "key": "pack_revenue_non_credit",
      "label": "Pack Revenue Non Credit",
      "type": "number"
    },
    {
      "key": "paid_up_share",
      "label": "Paid Up Share",
      "type": "number"
    }
  ],
  "4": [
    {
      "key": "type_society",
      "label": "Type Society",
      "type": "number"
    },
    {
      "key": "farming_mech",
      "label": "Farming Mech",
      "type": "text"
    },
    {
      "key": "irrigation_means",
      "label": "Irrigation Means",
      "type": "text"
    },
    {
      "key": "has_land",
      "label": "Has Land",
      "type": "boolean"
    },
    {
      "key": "land_owned",
      "label": "Land Owned",
      "type": "number"
    },
    {
      "key": "land_leased",
      "label": "Land Leased",
      "type": "number"
    },
    {
      "key": "land_allotted",
      "label": "Land Allotted",
      "type": "number"
    }
  ],
  "5": [
    {
      "key": "has_land",
      "label": "Has Land",
      "type": "boolean"
    },
    {
      "key": "individual_member",
      "label": "Individual Member",
      "type": "number"
    },
    {
      "key": "institutional_member",
      "label": "Institutional Member",
      "type": "number"
    },
    {
      "key": "total_members",
      "label": "Total Members",
      "type": "number"
    },
    {
      "key": "type_raw",
      "label": "Type Raw",
      "type": "text"
    },
    {
      "key": "common_work_place",
      "label": "Common Work Place",
      "type": "boolean"
    },
    {
      "key": "workplace_operate",
      "label": "Workplace Operate",
      "type": "number"
    },
    {
      "key": "is_work_by_member",
      "label": "Is Work By Member",
      "type": "boolean"
    },
    {
      "key": "is_training_provide",
      "label": "Is Training Provide",
      "type": "boolean"
    },
    {
      "key": "is_raw_provide",
      "label": "Is Raw Provide",
      "type": "boolean"
    },
    {
      "key": "is_raw_easy_avail",
      "label": "Is Raw Easy Avail",
      "type": "boolean"
    },
    {
      "key": "is_waste_generate",
      "label": "Is Waste Generate",
      "type": "boolean"
    },
    {
      "key": "is_waste_facility",
      "label": "Is Waste Facility",
      "type": "boolean"
    },
    {
      "key": "is_product_sale_out",
      "label": "Is Product Sale Out",
      "type": "boolean"
    },
    {
      "key": "facilities",
      "label": "Facilities",
      "type": "text"
    }
  ],
  "6": [
    {
      "key": "has_land",
      "label": "Has Land",
      "type": "boolean"
    },
    {
      "key": "individual_member",
      "label": "Individual Member",
      "type": "number"
    },
    {
      "key": "institutional_member",
      "label": "Institutional Member",
      "type": "number"
    },
    {
      "key": "total_members",
      "label": "Total Members",
      "type": "number"
    },
    {
      "key": "type_product",
      "label": "Type Product",
      "type": "text"
    },
    {
      "key": "common_work_place",
      "label": "Common Work Place",
      "type": "boolean"
    },
    {
      "key": "workplace_operate",
      "label": "Workplace Operate",
      "type": "number"
    },
    {
      "key": "is_work_by_member",
      "label": "Is Work By Member",
      "type": "boolean"
    },
    {
      "key": "is_training_provide",
      "label": "Is Training Provide",
      "type": "boolean"
    },
    {
      "key": "is_raw_provide",
      "label": "Is Raw Provide",
      "type": "boolean"
    },
    {
      "key": "is_raw_easy_avail",
      "label": "Is Raw Easy Avail",
      "type": "boolean"
    },
    {
      "key": "is_waste_generate",
      "label": "Is Waste Generate",
      "type": "boolean"
    },
    {
      "key": "is_waste_facility",
      "label": "Is Waste Facility",
      "type": "boolean"
    },
    {
      "key": "is_operate_retail",
      "label": "Is Operate Retail",
      "type": "boolean"
    },
    {
      "key": "no_of_retail",
      "label": "No Of Retail",
      "type": "number"
    },
    {
      "key": "facilities",
      "label": "Facilities",
      "type": "text"
    }
  ],
  "7": [
    {
      "key": "individual_member",
      "label": "Individual Member",
      "type": "number"
    },
    {
      "key": "institutional_member",
      "label": "Institutional Member",
      "type": "number"
    },
    {
      "key": "total_members",
      "label": "Total Members",
      "type": "number"
    },
    {
      "key": "is_operate_retail",
      "label": "Is Operate Retail",
      "type": "boolean"
    },
    {
      "key": "no_of_retail",
      "label": "No Of Retail",
      "type": "number"
    },
    {
      "key": "facilities",
      "label": "Facilities",
      "type": "text"
    }
  ],
  "8": [
    {
      "key": "type_society",
      "label": "Type Society",
      "type": "number"
    },
    {
      "key": "individual_member",
      "label": "Individual Member",
      "type": "number"
    },
    {
      "key": "institutional_member",
      "label": "Institutional Member",
      "type": "number"
    },
    {
      "key": "total_members",
      "label": "Total Members",
      "type": "number"
    },
    {
      "key": "credit_provided",
      "label": "Credit Provided",
      "type": "number"
    },
    {
      "key": "annual_expenses",
      "label": "Annual Expenses",
      "type": "number"
    },
    {
      "key": "loan_outstanding",
      "label": "Loan Outstanding",
      "type": "number"
    },
    {
      "key": "is_bank_mitra",
      "label": "Is Bank Mitra",
      "type": "boolean"
    },
    {
      "key": "bank_mitra_details",
      "label": "Bank Mitra Details",
      "type": "text"
    },
    {
      "key": "is_micro_atm",
      "label": "Is Micro Atm",
      "type": "boolean"
    },
    {
      "key": "micro_atm_details",
      "label": "Micro Atm Details",
      "type": "text"
    },
    {
      "key": "facilities",
      "label": "Facilities",
      "type": "text"
    },
    {
      "key": "paid_up_share_date",
      "label": "Paid Up Share Date",
      "type": "date"
    }
  ],
  "9": [
    {
      "key": "type_society",
      "label": "Type Society",
      "type": "number"
    },
    {
      "key": "has_land",
      "label": "Has Land",
      "type": "boolean"
    },
    {
      "key": "individual_member",
      "label": "Individual Member",
      "type": "number"
    },
    {
      "key": "institutional_member",
      "label": "Institutional Member",
      "type": "number"
    },
    {
      "key": "level_of_edu",
      "label": "Level Of Edu",
      "type": "number"
    },
    {
      "key": "duration_of_course",
      "label": "Duration Of Course",
      "type": "number"
    },
    {
      "key": "level_and_duration_of_course",
      "label": "Level And Duration Of Course",
      "type": "text"
    },
    {
      "key": "course_in_audit",
      "label": "Course In Audit",
      "type": "number"
    },
    {
      "key": "stu_in_audit",
      "label": "Stu In Audit",
      "type": "number"
    },
    {
      "key": "training_course_in_audit",
      "label": "Training Course In Audit",
      "type": "number"
    },
    {
      "key": "participants_in_audit",
      "label": "Participants In Audit",
      "type": "number"
    },
    {
      "key": "course_international_participant",
      "label": "Course International Participant",
      "type": "boolean"
    },
    {
      "key": "no_of_training_course",
      "label": "No Of Training Course",
      "type": "number"
    },
    {
      "key": "attended_training",
      "label": "Attended Training",
      "type": "number"
    },
    {
      "key": "society_recruit",
      "label": "Society Recruit",
      "type": "boolean"
    },
    {
      "key": "no_regular_faculty",
      "label": "No Regular Faculty",
      "type": "number"
    },
    {
      "key": "no_other_faculty",
      "label": "No Other Faculty",
      "type": "number"
    },
    {
      "key": "facilities",
      "label": "Facilities",
      "type": "text"
    }
  ],
  "10": [
    {
      "key": "has_land",
      "label": "Has Land",
      "type": "boolean"
    },
    {
      "key": "land_owned",
      "label": "Land Owned",
      "type": "number"
    },
    {
      "key": "land_leased",
      "label": "Land Leased",
      "type": "number"
    },
    {
      "key": "land_allotted",
      "label": "Land Allotted",
      "type": "number"
    },
    {
      "key": "pack_total_outstanding_loan",
      "label": "Pack Total Outstanding Loan",
      "type": "number"
    },
    {
      "key": "pack_revenue_non_credit",
      "label": "Pack Revenue Non Credit",
      "type": "number"
    },
    {
      "key": "is_pest_dist",
      "label": "Is Pest Dist",
      "type": "boolean"
    },
    {
      "key": "pest_qty_mt",
      "label": "Pest Qty Mt",
      "type": "number"
    },
    {
      "key": "is_fertilizer_centre",
      "label": "Is Fertilizer Centre",
      "type": "boolean"
    },
    {
      "key": "fertilizer_qty_mt",
      "label": "Fertilizer Qty Mt",
      "type": "number"
    },
    {
      "key": "is_pmksk",
      "label": "Is Pmksk",
      "type": "boolean"
    },
    {
      "key": "is_seed_dist",
      "label": "Is Seed Dist",
      "type": "boolean"
    },
    {
      "key": "seed_qty_mt",
      "label": "Seed Qty Mt",
      "type": "number"
    },
    {
      "key": "is_procurement",
      "label": "Is Procurement",
      "type": "boolean"
    },
    {
      "key": "procurement_qty_mt",
      "label": "Procurement Qty Mt",
      "type": "number"
    },
    {
      "key": "is_custom_hire_centre",
      "label": "Is Custom Hire Centre",
      "type": "boolean"
    },
    {
      "key": "custom_hire_equipment",
      "label": "Custom Hire Equipment",
      "type": "text"
    },
    {
      "key": "is_dry_storage",
      "label": "Is Dry Storage",
      "type": "boolean"
    },
    {
      "key": "dry_storage_capicity",
      "label": "Dry Storage Capicity",
      "type": "number"
    },
    {
      "key": "is_world_grain_storage",
      "label": "Is World Grain Storage",
      "type": "boolean"
    },
    {
      "key": "world_grain_cap_mt",
      "label": "World Grain Cap Mt",
      "type": "number"
    },
    {
      "key": "is_cold_storage",
      "label": "Is Cold Storage",
      "type": "boolean"
    },
    {
      "key": "cold_storage_capicity",
      "label": "Cold Storage Capicity",
      "type": "number"
    },
    {
      "key": "is_milk_collection",
      "label": "Is Milk Collection",
      "type": "boolean"
    },
    {
      "key": "milk_per_day_litres",
      "label": "Milk Per Day Litres",
      "type": "number"
    },
    {
      "key": "milk_capicity_unit",
      "label": "Milk Capicity Unit",
      "type": "text"
    },
    {
      "key": "is_fishery_activities",
      "label": "Is Fishery Activities",
      "type": "boolean"
    },
    {
      "key": "pack_annual_fish_catch",
      "label": "Pack Annual Fish Catch",
      "type": "number"
    },
    {
      "key": "is_food_processing",
      "label": "Is Food Processing",
      "type": "boolean"
    },
    {
      "key": "food_processing_details",
      "label": "Food Processing Details",
      "type": "text"
    },
    {
      "key": "is_csc",
      "label": "Is Csc",
      "type": "boolean"
    },
    {
      "key": "csc_revenue_per_month",
      "label": "Csc Revenue Per Month",
      "type": "number"
    },
    {
      "key": "is_fpo",
      "label": "Is Fpo",
      "type": "boolean"
    },
    {
      "key": "is_lpg",
      "label": "Is Lpg",
      "type": "boolean"
    },
    {
      "key": "is_petrol_diesel",
      "label": "Is Petrol Diesel",
      "type": "boolean"
    },
    {
      "key": "is_retail_petrol",
      "label": "Is Retail Petrol",
      "type": "boolean"
    },
    {
      "key": "is_pmbjp",
      "label": "Is Pmbjp",
      "type": "boolean"
    },
    {
      "key": "pmbjp_monthly_revenue",
      "label": "Pmbjp Monthly Revenue",
      "type": "number"
    },
    {
      "key": "is_pm_kusum",
      "label": "Is Pm Kusum",
      "type": "boolean"
    },
    {
      "key": "is_bank_mitra",
      "label": "Is Bank Mitra",
      "type": "boolean"
    },
    {
      "key": "bank_mitra_details",
      "label": "Bank Mitra Details",
      "type": "text"
    },
    {
      "key": "is_micro_atm",
      "label": "Is Micro Atm",
      "type": "boolean"
    },
    {
      "key": "micro_atm_details",
      "label": "Micro Atm Details",
      "type": "text"
    },
    {
      "key": "lgs_capacity",
      "label": "Lgs Capacity",
      "type": "number"
    },
    {
      "key": "authorised_share",
      "label": "Authorised Share",
      "type": "number"
    },
    {
      "key": "paid_up_share",
      "label": "Paid Up Share",
      "type": "number"
    }
  ],
  "11": [
    {
      "key": "individual_member",
      "label": "Individual Member",
      "type": "number"
    },
    {
      "key": "institutional_member",
      "label": "Institutional Member",
      "type": "number"
    },
    {
      "key": "total_members",
      "label": "Total Members",
      "type": "number"
    },
    {
      "key": "type_raw",
      "label": "Type Raw",
      "type": "text"
    },
    {
      "key": "type_produce",
      "label": "Type Produce",
      "type": "text"
    },
    {
      "key": "common_work_place",
      "label": "Common Work Place",
      "type": "boolean"
    },
    {
      "key": "workplace_operate",
      "label": "Workplace Operate",
      "type": "number"
    },
    {
      "key": "is_work_by_member",
      "label": "Is Work By Member",
      "type": "boolean"
    },
    {
      "key": "is_training_provide",
      "label": "Is Training Provide",
      "type": "boolean"
    },
    {
      "key": "is_raw_provide",
      "label": "Is Raw Provide",
      "type": "boolean"
    },
    {
      "key": "is_raw_easy_avail",
      "label": "Is Raw Easy Avail",
      "type": "boolean"
    },
    {
      "key": "is_waste_generate",
      "label": "Is Waste Generate",
      "type": "boolean"
    },
    {
      "key": "is_waste_facility",
      "label": "Is Waste Facility",
      "type": "boolean"
    },
    {
      "key": "is_operate_retail",
      "label": "Is Operate Retail",
      "type": "boolean"
    },
    {
      "key": "no_of_retail",
      "label": "No Of Retail",
      "type": "number"
    },
    {
      "key": "is_product_sale_out",
      "label": "Is Product Sale Out",
      "type": "boolean"
    },
    {
      "key": "facilities",
      "label": "Facilities",
      "type": "text"
    }
  ],
  "12": [
    {
      "key": "power_loom_type",
      "label": "Power Loom Type",
      "type": "text"
    },
    {
      "key": "hand_loom_type",
      "label": "Hand Loom Type",
      "type": "text"
    },
    {
      "key": "hand_loom_other_type",
      "label": "Hand Loom Other Type",
      "type": "text"
    },
    {
      "key": "no_of_loom",
      "label": "No Of Loom",
      "type": "number"
    },
    {
      "key": "raw_product_taken",
      "label": "Raw Product Taken",
      "type": "boolean"
    },
    {
      "key": "raw_material_available",
      "label": "Raw Material Available",
      "type": "boolean"
    },
    {
      "key": "waste_generate",
      "label": "Waste Generate",
      "type": "boolean"
    },
    {
      "key": "waste_available",
      "label": "Waste Available",
      "type": "boolean"
    },
    {
      "key": "operate_retail",
      "label": "Operate Retail",
      "type": "boolean"
    },
    {
      "key": "no_of_retail",
      "label": "No Of Retail",
      "type": "number"
    },
    {
      "key": "product_sale_out",
      "label": "Product Sale Out",
      "type": "boolean"
    },
    {
      "key": "operated_member_themself",
      "label": "Operated Member Themself",
      "type": "boolean"
    },
    {
      "key": "is_user_work_divide",
      "label": "Is User Work Divide",
      "type": "boolean"
    },
    {
      "key": "type_of_activities_khadi_gram",
      "label": "Type Of Activities Khadi Gram",
      "type": "text"
    },
    {
      "key": "do_you_want_to_enter_type_products_produced",
      "label": "Do You Want To Enter Type Products Produced",
      "type": "boolean"
    },
    {
      "key": "fswm_comp",
      "label": "Fswm Comp",
      "type": "boolean"
    }
  ],
  "13": [
    {
      "key": "type_society",
      "label": "Type Society",
      "type": "number"
    },
    {
      "key": "has_land",
      "label": "Has Land",
      "type": "boolean"
    },
    {
      "key": "annual_expenses",
      "label": "Annual Expenses",
      "type": "number"
    },
    {
      "key": "loan_facilities",
      "label": "Loan Facilities",
      "type": "boolean"
    },
    {
      "key": "number_of_houses_audit_year",
      "label": "Number Of Houses Audit Year",
      "type": "number"
    },
    {
      "key": "number_of_houses_during_year",
      "label": "Number Of Houses During Year",
      "type": "number"
    },
    {
      "key": "number_of_houses_construction",
      "label": "Number Of Houses Construction",
      "type": "number"
    },
    {
      "key": "facilities",
      "label": "Facilities",
      "type": "number"
    }
  ],
  "14": [
    {
      "key": "type_raw",
      "label": "Type Raw",
      "type": "text"
    },
    {
      "key": "type_produce",
      "label": "Type Produce",
      "type": "text"
    },
    {
      "key": "common_work_place",
      "label": "Common Work Place",
      "type": "boolean"
    },
    {
      "key": "workplace_operate",
      "label": "Workplace Operate",
      "type": "number"
    },
    {
      "key": "is_work_by_member",
      "label": "Is Work By Member",
      "type": "boolean"
    },
    {
      "key": "is_training_provide",
      "label": "Is Training Provide",
      "type": "boolean"
    },
    {
      "key": "is_raw_provide",
      "label": "Is Raw Provide",
      "type": "boolean"
    },
    {
      "key": "is_raw_easy_avail",
      "label": "Is Raw Easy Avail",
      "type": "boolean"
    },
    {
      "key": "is_waste_generate",
      "label": "Is Waste Generate",
      "type": "boolean"
    },
    {
      "key": "is_waste_facility",
      "label": "Is Waste Facility",
      "type": "boolean"
    },
    {
      "key": "is_operate_retail",
      "label": "Is Operate Retail",
      "type": "boolean"
    },
    {
      "key": "no_of_retail",
      "label": "No Of Retail",
      "type": "number"
    },
    {
      "key": "is_product_sale_out",
      "label": "Is Product Sale Out",
      "type": "boolean"
    },
    {
      "key": "facilities",
      "label": "Facilities",
      "type": "number"
    },
    {
      "key": "paid_up_share",
      "label": "Paid Up Share",
      "type": "number"
    }
  ],
  "15": [
    {
      "key": "type_society",
      "label": "Type Society",
      "type": "number"
    },
    {
      "key": "annual_expenses",
      "label": "Annual Expenses",
      "type": "number"
    },
    {
      "key": "work_allot_state_dist_federation",
      "label": "Work Allot State Dist Federation",
      "type": "boolean"
    },
    {
      "key": "work_guide_state_dist_federation",
      "label": "Work Guide State Dist Federation",
      "type": "boolean"
    },
    {
      "key": "concession_state_gov",
      "label": "Concession State Gov",
      "type": "boolean"
    },
    {
      "key": "concession_centre_gov",
      "label": "Concession Centre Gov",
      "type": "boolean"
    },
    {
      "key": "facilities",
      "label": "Facilities",
      "type": "number"
    }
  ],
  "16": [
    {
      "key": "has_land",
      "label": "Has Land",
      "type": "boolean"
    },
    {
      "key": "land_owned",
      "label": "Land Owned",
      "type": "number"
    },
    {
      "key": "land_leased",
      "label": "Land Leased",
      "type": "number"
    },
    {
      "key": "land_allotted",
      "label": "Land Allotted",
      "type": "number"
    },
    {
      "key": "pack_total_outstanding_loan",
      "label": "Pack Total Outstanding Loan",
      "type": "number"
    },
    {
      "key": "pack_revenue_non_credit",
      "label": "Pack Revenue Non Credit",
      "type": "number"
    },
    {
      "key": "is_pest_dist",
      "label": "Is Pest Dist",
      "type": "boolean"
    },
    {
      "key": "pest_qty_mt",
      "label": "Pest Qty Mt",
      "type": "number"
    },
    {
      "key": "is_fertilizer_centre",
      "label": "Is Fertilizer Centre",
      "type": "boolean"
    },
    {
      "key": "fertilizer_qty_mt",
      "label": "Fertilizer Qty Mt",
      "type": "number"
    },
    {
      "key": "is_pmksk",
      "label": "Is Pmksk",
      "type": "boolean"
    },
    {
      "key": "is_seed_dist",
      "label": "Is Seed Dist",
      "type": "boolean"
    },
    {
      "key": "seed_qty_mt",
      "label": "Seed Qty Mt",
      "type": "number"
    },
    {
      "key": "is_procurement",
      "label": "Is Procurement",
      "type": "boolean"
    },
    {
      "key": "procurement_qty_mt",
      "label": "Procurement Qty Mt",
      "type": "number"
    },
    {
      "key": "is_custom_hire_centre",
      "label": "Is Custom Hire Centre",
      "type": "boolean"
    },
    {
      "key": "custom_hire_equipment",
      "label": "Custom Hire Equipment",
      "type": "text"
    },
    {
      "key": "is_dry_storage",
      "label": "Is Dry Storage",
      "type": "boolean"
    },
    {
      "key": "dry_storage_capicity",
      "label": "Dry Storage Capicity",
      "type": "number"
    },
    {
      "key": "is_world_grain_storage",
      "label": "Is World Grain Storage",
      "type": "boolean"
    },
    {
      "key": "world_grain_cap_mt",
      "label": "World Grain Cap Mt",
      "type": "number"
    },
    {
      "key": "is_cold_storage",
      "label": "Is Cold Storage",
      "type": "boolean"
    },
    {
      "key": "cold_storage_capicity",
      "label": "Cold Storage Capicity",
      "type": "number"
    },
    {
      "key": "is_milk_collection",
      "label": "Is Milk Collection",
      "type": "boolean"
    },
    {
      "key": "milk_per_day_litres",
      "label": "Milk Per Day Litres",
      "type": "number"
    },
    {
      "key": "milk_capicity_unit",
      "label": "Milk Capicity Unit",
      "type": "text"
    },
    {
      "key": "is_fishery_activities",
      "label": "Is Fishery Activities",
      "type": "boolean"
    },
    {
      "key": "pack_annual_fish_catch",
      "label": "Pack Annual Fish Catch",
      "type": "number"
    },
    {
      "key": "is_food_processing",
      "label": "Is Food Processing",
      "type": "boolean"
    },
    {
      "key": "food_processing_details",
      "label": "Food Processing Details",
      "type": "text"
    },
    {
      "key": "is_csc",
      "label": "Is Csc",
      "type": "boolean"
    },
    {
      "key": "csc_revenue_per_month",
      "label": "Csc Revenue Per Month",
      "type": "number"
    },
    {
      "key": "is_fpo",
      "label": "Is Fpo",
      "type": "boolean"
    },
    {
      "key": "is_lpg",
      "label": "Is Lpg",
      "type": "boolean"
    },
    {
      "key": "is_petrol_diesel",
      "label": "Is Petrol Diesel",
      "type": "boolean"
    },
    {
      "key": "is_retail_petrol",
      "label": "Is Retail Petrol",
      "type": "boolean"
    },
    {
      "key": "is_pmbjp",
      "label": "Is Pmbjp",
      "type": "boolean"
    },
    {
      "key": "pmbjp_monthly_revenue",
      "label": "Pmbjp Monthly Revenue",
      "type": "number"
    },
    {
      "key": "is_pm_kusum",
      "label": "Is Pm Kusum",
      "type": "boolean"
    },
    {
      "key": "is_bank_mitra",
      "label": "Is Bank Mitra",
      "type": "boolean"
    },
    {
      "key": "bank_mitra_details",
      "label": "Bank Mitra Details",
      "type": "text"
    },
    {
      "key": "is_micro_atm",
      "label": "Is Micro Atm",
      "type": "boolean"
    },
    {
      "key": "micro_atm_details",
      "label": "Micro Atm Details",
      "type": "text"
    },
    {
      "key": "lgs_capacity",
      "label": "Lgs Capacity",
      "type": "number"
    },
    {
      "key": "authorised_share",
      "label": "Authorised Share",
      "type": "number"
    },
    {
      "key": "paid_up_share",
      "label": "Paid Up Share",
      "type": "number"
    }
  ],
  "17": [
    {
      "key": "type_society",
      "label": "Type Society",
      "type": "text"
    },
    {
      "key": "type_produce",
      "label": "Type Produce",
      "type": "text"
    },
    {
      "key": "individual_member",
      "label": "Individual Member",
      "type": "number"
    },
    {
      "key": "institutional_member",
      "label": "Institutional Member",
      "type": "number"
    },
    {
      "key": "total_members",
      "label": "Total Members",
      "type": "number"
    },
    {
      "key": "facilities",
      "label": "Facilities",
      "type": "text"
    },
    {
      "key": "paid_up_share",
      "label": "Paid Up Share",
      "type": "number"
    }
  ],
  "18": [
    {
      "key": "has_land",
      "label": "Has Land",
      "type": "boolean"
    },
    {
      "key": "has_warehouses",
      "label": "Has Warehouses",
      "type": "boolean"
    },
    {
      "key": "capacity_warehouses",
      "label": "Capacity Warehouses",
      "type": "number"
    },
    {
      "key": "facilities",
      "label": "Facilities",
      "type": "text"
    }
  ],
  "19": [
    {
      "key": "has_land",
      "label": "Has Land",
      "type": "boolean"
    },
    {
      "key": "facilities",
      "label": "Facilities",
      "type": "text"
    },
    {
      "key": "paid_up_share_date",
      "label": "Paid Up Share Date",
      "type": "date"
    }
  ],
  "20": [
    {
      "key": "sec_activity",
      "label": "Sec Activity",
      "type": "text"
    },
    {
      "key": "facilities",
      "label": "Facilities",
      "type": "text"
    },
    {
      "key": "has_storage",
      "label": "Has Storage",
      "type": "boolean"
    },
    {
      "key": "storage_capacity",
      "label": "Storage Capacity",
      "type": "number"
    },
    {
      "key": "is_operate_retail",
      "label": "Is Operate Retail",
      "type": "boolean"
    },
    {
      "key": "no_of_retail",
      "label": "No Of Retail",
      "type": "number"
    }
  ],
  "21": [
    {
      "key": "type_society",
      "label": "Type Society",
      "type": "text"
    },
    {
      "key": "common_work_place",
      "label": "Common Work Place",
      "type": "boolean"
    },
    {
      "key": "no_rear_house",
      "label": "No Rear House",
      "type": "number"
    },
    {
      "key": "is_work_by_member",
      "label": "Is Work By Member",
      "type": "boolean"
    },
    {
      "key": "is_training_provide",
      "label": "Is Training Provide",
      "type": "boolean"
    },
    {
      "key": "is_rear_appliance",
      "label": "Is Rear Appliance",
      "type": "boolean"
    },
    {
      "key": "is_mulberry_easy_available",
      "label": "Is Mulberry Easy Available",
      "type": "boolean"
    },
    {
      "key": "is_cleaning_facility_cocoon",
      "label": "Is Cleaning Facility Cocoon",
      "type": "boolean"
    },
    {
      "key": "is_spinning_weav",
      "label": "Is Spinning Weav",
      "type": "boolean"
    },
    {
      "key": "is_waste_facility",
      "label": "Is Waste Facility",
      "type": "boolean"
    },
    {
      "key": "is_operate_retail",
      "label": "Is Operate Retail",
      "type": "boolean"
    },
    {
      "key": "no_of_retail",
      "label": "No Of Retail",
      "type": "number"
    },
    {
      "key": "facilities",
      "label": "Facilities",
      "type": "text"
    }
  ],
  "22": [
    {
      "key": "type_society",
      "label": "Type Society",
      "type": "text"
    },
    {
      "key": "type_social_culture_activity",
      "label": "Type Social Culture Activity",
      "type": "text"
    },
    {
      "key": "has_common",
      "label": "Has Common",
      "type": "boolean"
    },
    {
      "key": "is_operate_by_member",
      "label": "Is Operate By Member",
      "type": "boolean"
    },
    {
      "key": "guidance_by_member",
      "label": "Guidance By Member",
      "type": "boolean"
    },
    {
      "key": "is_operate_vehicle",
      "label": "Is Operate Vehicle",
      "type": "boolean"
    },
    {
      "key": "no_of_vehicle",
      "label": "No Of Vehicle",
      "type": "number"
    },
    {
      "key": "facilities",
      "label": "Facilities",
      "type": "text"
    }
  ],
  "23": [
    {
      "key": "suger_mills_no",
      "label": "Suger Mills No",
      "type": "number"
    },
    {
      "key": "build_up_area",
      "label": "Build Up Area",
      "type": "number"
    },
    {
      "key": "open_land_area",
      "label": "Open Land Area",
      "type": "number"
    },
    {
      "key": "total_area",
      "label": "Total Area",
      "type": "number"
    },
    {
      "key": "liecensed_capicity",
      "label": "Liecensed Capicity",
      "type": "number"
    },
    {
      "key": "installed_capicity",
      "label": "Installed Capicity",
      "type": "number"
    },
    {
      "key": "crushing_period_start",
      "label": "Crushing Period Start",
      "type": "text"
    },
    {
      "key": "crushing_period_end",
      "label": "Crushing Period End",
      "type": "text"
    },
    {
      "key": "product_produced",
      "label": "Product Produced",
      "type": "text"
    },
    {
      "key": "retail_shops",
      "label": "Retail Shops",
      "type": "boolean"
    },
    {
      "key": "retail_shops_no",
      "label": "Retail Shops No",
      "type": "number"
    },
    {
      "key": "sugercane_input_provided",
      "label": "Sugercane Input Provided",
      "type": "boolean"
    },
    {
      "key": "loan_facility",
      "label": "Loan Facility",
      "type": "boolean"
    },
    {
      "key": "waste_management",
      "label": "Waste Management",
      "type": "boolean"
    },
    {
      "key": "central_government_benefits",
      "label": "Central Government Benefits",
      "type": "boolean"
    },
    {
      "key": "state_government_benefits",
      "label": "State Government Benefits",
      "type": "boolean"
    }
  ],
  "24": [
    {
      "key": "type_society",
      "label": "Type Society",
      "type": "number"
    },
    {
      "key": "pool_resource",
      "label": "Pool Resource",
      "type": "boolean"
    },
    {
      "key": "any_resource_taken",
      "label": "Any Resource Taken",
      "type": "boolean"
    },
    {
      "key": "is_right_vested",
      "label": "Is Right Vested",
      "type": "boolean"
    },
    {
      "key": "facilities",
      "label": "Facilities",
      "type": "text"
    }
  ],
  "25": [
    {
      "key": "type_society",
      "label": "Type Society",
      "type": "number"
    },
    {
      "key": "type_owner",
      "label": "Type Owner",
      "type": "number"
    },
    {
      "key": "bus_type_detail",
      "label": "Bus Type Detail",
      "type": "number"
    },
    {
      "key": "truck_type_detail",
      "label": "Truck Type Detail",
      "type": "number"
    },
    {
      "key": "other_type_detail",
      "label": "Other Type Detail",
      "type": "number"
    },
    {
      "key": "no_passenger_vehicle",
      "label": "No Passenger Vehicle",
      "type": "number"
    },
    {
      "key": "no_member_travel",
      "label": "No Member Travel",
      "type": "number"
    },
    {
      "key": "no_freight_vehicle",
      "label": "No Freight Vehicle",
      "type": "number"
    },
    {
      "key": "quantity_good_transport",
      "label": "Quantity Good Transport",
      "type": "number"
    },
    {
      "key": "member_themself",
      "label": "Member Themself",
      "type": "boolean"
    },
    {
      "key": "is_user_transport_facility",
      "label": "Is User Transport Facility",
      "type": "boolean"
    }
  ],
  "26": [
    {
      "key": "type_society",
      "label": "Type Society",
      "type": "number"
    },
    {
      "key": "state_district_federation",
      "label": "State District Federation",
      "type": "boolean"
    },
    {
      "key": "society_provide_raw_material",
      "label": "Society Provide Raw Material",
      "type": "boolean"
    },
    {
      "key": "facilities",
      "label": "Facilities",
      "type": "text"
    }
  ],
  "27": [
    {
      "key": "ucb_branch",
      "label": "Ucb Branch",
      "type": "number"
    },
    {
      "key": "has_nafcub",
      "label": "Has Nafcub",
      "type": "boolean"
    },
    {
      "key": "annual_income",
      "label": "Annual Income",
      "type": "number"
    },
    {
      "key": "annual_ucb_expenditr",
      "label": "Annual Ucb Expenditr",
      "type": "number"
    },
    {
      "key": "asset_ucb",
      "label": "Asset Ucb",
      "type": "number"
    },
    {
      "key": "liability_ucb",
      "label": "Liability Ucb",
      "type": "number"
    },
    {
      "key": "loan_outstanding",
      "label": "Loan Outstanding",
      "type": "number"
    },
    {
      "key": "is_gov_scheme_implemented",
      "label": "Is Gov Scheme Implemented",
      "type": "boolean"
    },
    {
      "key": "is_computerized",
      "label": "Is Computerized",
      "type": "boolean"
    },
    {
      "key": "no_computer_working",
      "label": "No Computer Working",
      "type": "number"
    },
    {
      "key": "have_ifsc",
      "label": "Have Ifsc",
      "type": "boolean"
    },
    {
      "key": "have_corebanking",
      "label": "Have Corebanking",
      "type": "boolean"
    },
    {
      "key": "have_doorstepservice",
      "label": "Have Doorstepservice",
      "type": "boolean"
    },
    {
      "key": "is_aeps",
      "label": "Is Aeps",
      "type": "boolean"
    },
    {
      "key": "offer_debitcard",
      "label": "Offer Debitcard",
      "type": "boolean"
    },
    {
      "key": "have_internetbanking",
      "label": "Have Internetbanking",
      "type": "boolean"
    },
    {
      "key": "offer_creditcard",
      "label": "Offer Creditcard",
      "type": "boolean"
    },
    {
      "key": "cibil_membership",
      "label": "Cibil Membership",
      "type": "boolean"
    },
    {
      "key": "conducting_gab",
      "label": "Conducting Gab",
      "type": "boolean"
    },
    {
      "key": "cgtmsemli_member",
      "label": "Cgtmsemli Member",
      "type": "boolean"
    },
    {
      "key": "is_saf_to_cust",
      "label": "Is Saf To Cust",
      "type": "boolean"
    },
    {
      "key": "networth",
      "label": "Networth",
      "type": "number"
    },
    {
      "key": "fswm_comp",
      "label": "Fswm Comp",
      "type": "boolean"
    }
  ],
  "28": [
    {
      "key": "type_society",
      "label": "Type Society",
      "type": "number"
    },
    {
      "key": "is_raw_material_taken",
      "label": "Is Raw Material Taken",
      "type": "boolean"
    },
    {
      "key": "facilities",
      "label": "Facilities",
      "type": "text"
    },
    {
      "key": "wocoop_facilities",
      "label": "Wocoop Facilities",
      "type": "text"
    }
  ],
  "29": [
    {
      "key": "power_loom_type",
      "label": "Power Loom Type",
      "type": "text"
    },
    {
      "key": "hand_loom_type",
      "label": "Hand Loom Type",
      "type": "text"
    },
    {
      "key": "hand_loom_other_type",
      "label": "Hand Loom Other Type",
      "type": "text"
    },
    {
      "key": "no_of_loom",
      "label": "No Of Loom",
      "type": "number"
    },
    {
      "key": "raw_product_taken",
      "label": "Raw Product Taken",
      "type": "boolean"
    },
    {
      "key": "raw_material_available",
      "label": "Raw Material Available",
      "type": "boolean"
    },
    {
      "key": "waste_generate",
      "label": "Waste Generate",
      "type": "boolean"
    },
    {
      "key": "waste_available",
      "label": "Waste Available",
      "type": "boolean"
    },
    {
      "key": "operate_retail",
      "label": "Operate Retail",
      "type": "boolean"
    },
    {
      "key": "no_of_retail",
      "label": "No Of Retail",
      "type": "number"
    },
    {
      "key": "product_sale_out",
      "label": "Product Sale Out",
      "type": "boolean"
    },
    {
      "key": "operated_member_themself",
      "label": "Operated Member Themself",
      "type": "boolean"
    },
    {
      "key": "is_user_work_divide",
      "label": "Is User Work Divide",
      "type": "boolean"
    },
    {
      "key": "type_of_activities_khadi_gram",
      "label": "Type Of Activities Khadi Gram",
      "type": "text"
    },
    {
      "key": "do_you_want_to_enter_type_products_produced",
      "label": "Do You Want To Enter Type Products Produced",
      "type": "boolean"
    },
    {
      "key": "fswm_comp",
      "label": "Fswm Comp",
      "type": "boolean"
    }
  ]
};
