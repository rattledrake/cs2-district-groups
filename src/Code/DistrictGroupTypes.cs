using Colossal.Serialization.Entities;
using Colossal.UI.Binding;
using Game.Prefabs;
using System;
using Unity.Collections;
using Unity.Entities;
using Unity.Mathematics;
using UnityEngine;

namespace DistrictGroups
{
    // Shared JSON-writing helpers for the mod's ECS types
    internal static class EntityJson
    {
        // Matches the JS-side Entity shape ({index, version}) explicitly, so the
        // wire format never depends on which writer extensions exist.
        internal static void WriteEntity(IJsonWriter writer, Entity entity)
        {
            writer.TypeBegin("Unity.Entities.Entity");
            writer.PropertyName("index");
            writer.Write(entity.Index);
            writer.PropertyName("version");
            writer.Write(entity.Version);
            writer.TypeEnd();
        }
    }

    public enum GroupServiceType : byte
    {
        Generic = 0,
        Police = 1,
        Fire = 2,
        Healthcare = 3,
        Deathcare = 4,
        Garbage = 5,
        EducationElementary = 6,
        EducationHighSchool = 7,
        EducationCollege = 8,
        EducationUniversity = 9,
        Post = 10,
        // The only type whose groups hold park districts, and the only one that holds no city districts.
        Parks = 11,
        // Detected per-building only (city halls, banks); never a group's own type, so it never appears in the group type picker.
        Administration = 12,
    }

    // Shared facts about a group's service type.
    public static class GroupServiceTypes
    {
        // Whether groups of this type hold park districts, where every other type holds city districts.
        public static bool HoldsParkDistricts(GroupServiceType type) => type == GroupServiceType.Parks;

        // The school level an education type teaches, or null for every other type.
        public static SchoolLevel? GetSchoolLevel(GroupServiceType type)
        {
            switch (type)
            {
                case GroupServiceType.EducationElementary: return SchoolLevel.Elementary;
                case GroupServiceType.EducationHighSchool: return SchoolLevel.HighSchool;
                case GroupServiceType.EducationCollege: return SchoolLevel.College;
                case GroupServiceType.EducationUniversity: return SchoolLevel.University;
                default: return null;
            }
        }
    }

    // What a policy asks for before a district can switch it on.
    public readonly struct PolicyRequirement
    {
        // Whether the city has yet to unlock the policy, which rules it out for every district.
        public readonly bool m_Locked;
        // How many visitors a park district has to have welcomed in total, or zero when the policy asks for none.
        public readonly int m_MinVisitors;

        public PolicyRequirement(bool locked, int minVisitors)
        {
            m_Locked = locked;
            m_MinVisitors = minVisitors;
        }

        // Whether a district can have the policy on, which one already carrying it always can while it is unlocked.
        public bool IsAvailableTo(int visitors, bool active) => !m_Locked && (active || visitors >= m_MinVisitors);
    }

    // A district policy as the group panel lists it, with the prefab display data its row reads.
    public readonly struct DistrictPolicy : IComparable<DistrictPolicy>
    {
        // The policy prefab entity, which is what a policy write names as its subject.
        public readonly Entity m_Policy;
        // The prefab name, which is also the hash the game keys Policy.TITLE and Policy.DESCRIPTION on.
        public readonly string m_Id;
        // Resolved icon uri, already fallen back to the game's placeholder when the prefab carries none.
        public readonly string m_Icon;
        // Whether the policy carries an adjustable value on top of being on or off.
        public readonly bool m_HasSlider;
        // The value's range, default and step; meaningless unless m_HasSlider.
        public readonly PolicySliderData m_Slider;
        // What a district has to live up to before it can have the policy on.
        public readonly PolicyRequirement m_Requirement;
        // The group a district can only have one active policy of, or a null group for a policy that stands alone.
        public readonly ExclusivePolicyData m_Exclusive;

        private readonly int m_Milestone;
        private readonly string m_LocalizedName;
        private readonly int m_Priority;

        // The value a district falls back to when it has never carried the policy.
        public float DefaultValue => m_HasSlider ? m_Slider.m_Default : 0f;

        public DistrictPolicy(
            Entity policy,
            string id,
            string localizedName,
            string icon,
            int milestone,
            int priority,
            bool hasSlider,
            PolicySliderData slider,
            PolicyRequirement requirement,
            ExclusivePolicyData exclusive)
        {
            m_Policy = policy;
            m_Id = id;
            m_LocalizedName = localizedName;
            m_Icon = icon;
            m_Milestone = milestone;
            m_Priority = priority;
            m_HasSlider = hasSlider;
            m_Slider = slider;
            m_Requirement = requirement;
            m_Exclusive = exclusive;
        }

        /*
            The keys the game's own policy lists sort by, which keeps the order players already know
            from the district info panel.
        */
        public int CompareTo(DistrictPolicy other)
        {
            int byMilestone = m_Milestone.CompareTo(other.m_Milestone);
            if (byMilestone != 0)
            {
                return byMilestone;
            }

            int byPriority = m_Priority.CompareTo(other.m_Priority);
            if (byPriority != 0)
            {
                return byPriority;
            }

            return string.Compare(m_LocalizedName, other.m_LocalizedName, StringComparison.Ordinal);
        }
    }

    // How one district has a policy set: whether it is switched on, and the value it carries.
    public struct DistrictPolicyState
    {
        public bool m_Active;
        public float m_Value;
    }

    // Resident totals for one district, or for a whole group once its districts are added together.
    // 
    // Kept as sums with their own divisors rather than as finished averages,
    // so adding two districts together yields the population-weighted average and not the average of averages.
    public struct DistrictStats
    {
        // Everyone living in the district, whether their household rents the place or only shelters there.
        public int m_Population;
        // Summed Citizen.Happiness, divided by m_LivingResidentCount for the average.
        public int m_HappinessSum;
        // Living residents only - the dead still occupy a household but have no happiness to average.
        public int m_LivingResidentCount;
        // Summed household wealth, divided by m_HouseholdCount for the average.
        public long m_WealthSum;
        // Summed household income, divided by m_HouseholdCount for the average.
        public long m_IncomeSum;
        // Resident households, excluding the tourists and commuters vanilla leaves out of its wealth average.
        public int m_HouseholdCount;
        // Living residents of settled households, which is the set the settled averages are drawn from.
        public int m_SettledResidentCount;
        // Summed chance that a settled resident enters each of the city's four school levels, one lane per level.
        public float4 m_EligibleSums;
        // Settled residents already enrolled at each school level, one lane per level - a subset of m_EligibleSums.
        public int4 m_EnrolledCounts;
        // Summed Game.Buildings.CrimeProducer.m_Crime, divided by m_CrimeProducerCount for the average.
        public float m_CrimeSum;
        // Crime-producing buildings the sum was drawn from.
        public int m_CrimeProducerCount;
        // Summed fire-hazard risk factor, divided by m_FireRiskBuildingCount for the average.
        public float m_FireRiskSum;
        // Flammable buildings the sum was drawn from.
        public int m_FireRiskBuildingCount;
        // Summed Citizen.m_Health over settled residents, divided by m_SettledResidentCount for the average.
        public int m_HealthSum;
        // Residents of this district currently occupying a hospital patient slot, wherever in the city that hospital is.
        public int m_ActivePatientCount;
        /*
            Summed chance that a living resident dies today, across both ways the game kills a citizen: old age, drawn
            from how far the death-rate curve climbs over the day, and illness, read off how far their health has fallen.
            A sum of chances, so it reads as an expected body count for the day rather than a headcount.
        */
        public float m_DeathRateSum;
        // Living residents the death chances were drawn from. Not a denominator, but it tells a district that loses
        // nobody apart from a sweep that ran before the city had loaded the parameters the rate is weighed against.
        public int m_DeathRateResidentCount;
        /*
            Garbage the district's garbage-producing buildings generate per day, from ConsumptionData.m_GarbageAccumulation.
            A rate rather than GarbageProducer.m_Garbage's uncollected pile: the pile measures whether trucks keep up,
            while the rate measures what the district causes, which is what a group's processing has to match.
        */
        public float m_GarbageAccumulationSum;
        // Garbage-producing buildings the rate was drawn from, which tells a district that generates nothing apart
        // from a sweep that saw nothing.
        public int m_GarbageProducerCount;
        // Summed MailProducer backlog, sending plus receiving, across the district's mail-producing buildings - the mail
        // waiting on the group's post facilities' storage.
        public int m_MailGenerationSum;
        // Park districts among the districts added together, which is 1 or 0 for a single district.
        public int m_ParkDistrictCount;
        // Summed AttractivenessProvider.m_Attractiveness across the park district's buildings.
        public int m_TouristAppealSum;
        // Average visits a month to the park district, added together across districts rather than averaged again.
        public int m_MonthlyVisitorSum;
        // Summed park ratings, each out of five stars, divided by m_RatedParkCount for the average.
        public float m_RatingSum;
        // Park districts with a rating, leaving out those free to enter or still waiting on a first review.
        public int m_RatedParkCount;

        // Folds another district's totals into these.
        public void Add(DistrictStats other)
        {
            m_Population += other.m_Population;
            m_HappinessSum += other.m_HappinessSum;
            m_LivingResidentCount += other.m_LivingResidentCount;
            m_WealthSum += other.m_WealthSum;
            m_IncomeSum += other.m_IncomeSum;
            m_HouseholdCount += other.m_HouseholdCount;
            m_SettledResidentCount += other.m_SettledResidentCount;
            m_EligibleSums += other.m_EligibleSums;
            m_EnrolledCounts += other.m_EnrolledCounts;
            m_CrimeSum += other.m_CrimeSum;
            m_CrimeProducerCount += other.m_CrimeProducerCount;
            m_FireRiskSum += other.m_FireRiskSum;
            m_FireRiskBuildingCount += other.m_FireRiskBuildingCount;
            m_HealthSum += other.m_HealthSum;
            m_ActivePatientCount += other.m_ActivePatientCount;
            m_DeathRateSum += other.m_DeathRateSum;
            m_DeathRateResidentCount += other.m_DeathRateResidentCount;
            m_GarbageAccumulationSum += other.m_GarbageAccumulationSum;
            m_GarbageProducerCount += other.m_GarbageProducerCount;
            m_MailGenerationSum += other.m_MailGenerationSum;
            m_ParkDistrictCount += other.m_ParkDistrictCount;
            m_TouristAppealSum += other.m_TouristAppealSum;
            m_MonthlyVisitorSum += other.m_MonthlyVisitorSum;
            m_RatingSum += other.m_RatingSum;
            m_RatedParkCount += other.m_RatedParkCount;
        }

        // The m_EligibleSums/m_EnrolledCounts lane a school level is counted in, or false for a level outside the city's
        // own four tiers.
        public static bool TryGetSchoolLane(int schoolLevel, out int lane)
        {
            lane = schoolLevel - (int)SchoolLevel.Elementary;
            return schoolLevel >= (int)SchoolLevel.Elementary && schoolLevel <= (int)SchoolLevel.University;
        }
    }


    // Turns a district's or a group's swept sums into the figures its panels read out.
    public readonly struct DistrictStatsReader
    {
        private readonly bool m_HasWealthBands;
        private readonly CitizenHappinessParameterData m_WealthBands;
        private readonly float m_MaxCrimeAccumulation;

        // Captures the city-wide parameters one payload's figures are measured against.
        public DistrictStatsReader(
            bool hasWealthBands,
            CitizenHappinessParameterData wealthBands,
            float maxCrimeAccumulation)
        {
            m_HasWealthBands = hasWealthBands;
            m_WealthBands = wealthBands;
            m_MaxCrimeAccumulation = maxCrimeAccumulation;
        }

        // Which happiness band the average resident falls in, or kNoValue
        public int Happiness(DistrictStats stats) =>
            stats.m_LivingResidentCount == 0
                ? DistrictGroupsUISystem.kNoValue
                : (int)Game.Citizens.CitizenUtils.GetHappinessKey(
                    stats.m_HappinessSum / stats.m_LivingResidentCount);

        // Which wealth band the average household falls in, or kNoValue
        public int Wealth(DistrictStats stats)
        {
            if (stats.m_HouseholdCount == 0 || !m_HasWealthBands)
            {
                return DistrictGroupsUISystem.kNoValue;
            }
            int averageWealth = (int)(stats.m_WealthSum / stats.m_HouseholdCount);
            CitizenHappinessParameterData bands = m_WealthBands;
            return (int)Game.UI.InGame.CitizenUIUtils.GetHouseholdWealthKey(averageWealth, bands);
        }

        public int Income(DistrictStats stats) =>
            stats.m_HouseholdCount == 0 ? DistrictGroupsUISystem.kNoValue : (int)(stats.m_IncomeSum / stats.m_HouseholdCount);

        // How many residents could enter this school level, rounded up from summed probabilities the way vanilla's
        // education infoview rounds it, or kNoValue for a group that teaches no level.
        public int Eligible(DistrictStats stats, SchoolLevel? level) =>
            level.HasValue && DistrictStats.TryGetSchoolLane((int)level.Value, out int lane)
                ? (int)math.ceil(stats.m_EligibleSums[lane])
                : DistrictGroupsUISystem.kNoValue;

        // How many residents are already enrolled at this school level, or kNoValue for a group that teaches no level.
        public int Enrolled(DistrictStats stats, SchoolLevel? level) =>
            level.HasValue && DistrictStats.TryGetSchoolLane((int)level.Value, out int lane)
                ? stats.m_EnrolledCounts[lane]
                : DistrictGroupsUISystem.kNoValue;

        // Average crime accumulation as a whole percent of PoliceConfigurationData.m_MaxCrimeAccumulation, or kNoValue
        public int CrimeChance(DistrictStats stats)
        {
            if (stats.m_CrimeProducerCount == 0 || m_MaxCrimeAccumulation <= 0f)
            {
                return DistrictGroupsUISystem.kNoValue;
            }

            float averageCrime = stats.m_CrimeSum / stats.m_CrimeProducerCount;
            return (int)math.round(100f * math.saturate(averageCrime / m_MaxCrimeAccumulation));
        }

        // Average fire risk across the district's flammable buildings, on vanilla's own 0-100 fire-hazard scale, or kNoValue
        public int FireRisk(DistrictStats stats) =>
            stats.m_FireRiskBuildingCount == 0
                ? DistrictGroupsUISystem.kNoValue
                : (int)math.round(math.clamp(stats.m_FireRiskSum / stats.m_FireRiskBuildingCount, 0f, 100f));

        // Average health across the district's settled residents, on Citizen.m_Health's own 0-100 scale, or kNoValue
        public int Health(DistrictStats stats) =>
            stats.m_SettledResidentCount == 0
                ? DistrictGroupsUISystem.kNoValue
                : (int)math.round((float)stats.m_HealthSum / stats.m_SettledResidentCount);

        // How many of the district's residents die in a day, rounded up from summed chances, or kNoValue
        public int DeathsPerDay(DistrictStats stats) =>
            stats.m_DeathRateResidentCount == 0
                ? DistrictGroupsUISystem.kNoValue
                : (int)math.ceil(math.max(0f, stats.m_DeathRateSum));

        // The garbage the district's own buildings generate per day, as a whole unit, or kNoValue when the sweep
        // found no garbage-producing buildings there at all.
        public int GarbageGeneration(DistrictStats stats) =>
            stats.m_GarbageProducerCount == 0
                ? DistrictGroupsUISystem.kNoValue
                : (int)math.round(math.max(0f, stats.m_GarbageAccumulationSum));

        // How strongly the park districts draw tourists to the city, or kNoValue when there are none.
        public int TouristAppeal(DistrictStats stats) =>
            stats.m_ParkDistrictCount == 0 ? DistrictGroupsUISystem.kNoValue : stats.m_TouristAppealSum;

        // How many visits the park districts average in a month, or kNoValue when there are none.
        public int MonthlyVisitors(DistrictStats stats) =>
            stats.m_ParkDistrictCount == 0 ? DistrictGroupsUISystem.kNoValue : stats.m_MonthlyVisitorSum;

        // The average rating of the park districts that have one, out of five stars, or kNoValue when none do.
        public float ParkRating(DistrictStats stats) =>
            stats.m_RatedParkCount == 0 ? DistrictGroupsUISystem.kNoValue : stats.m_RatingSum / stats.m_RatedParkCount;
    }

    // A named, typed set of base districts.
    public struct DistrictGroupData : IComponentData, IQueryTypeParameter, ISerializable
    {
        public GroupServiceType m_Type;
        public FixedString64Bytes m_Name;
        public Color m_Color;

        public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
        {
            writer.Write((byte)4);
            writer.Write((byte)m_Type);
            writer.Write(m_Name.ToString());
            writer.Write(m_Color.r);
            writer.Write(m_Color.g);
            writer.Write(m_Color.b);
            writer.Write(m_Color.a);
        }

        public void Deserialize<TReader>(TReader reader) where TReader : IReader
        {
            reader.Read(out byte version);
            reader.Read(out byte type);
            /*
                Versions before 4 gave bytes 11 and 12 to types whose groups held city districts. Those types
                were folded into Generic, so either byte from an older save reads as Generic rather than as
                the type that byte names now, which could not keep the districts the group already has.
            */
            if (version < 4 && (type == 11 || type == 12))
            {
                type = (byte)GroupServiceType.Generic;
            }
            m_Type = (GroupServiceType)type;
            reader.Read(out string name);
            m_Name = name;
            if (version >= 2)
            {
                reader.Read(out float r);
                reader.Read(out float g);
                reader.Read(out float b);
                reader.Read(out float a);
                m_Color = new Color(r, g, b, a);
            }
            else
            {
                m_Color = new Color(0f, 0f, 0f, -1f);
            }
        }
    }

    public struct DistrictGroupMember : IBufferElementData, ISerializable
    {
        public Entity m_District;

        public DistrictGroupMember(Entity district)
        {
            m_District = district;
        }

        public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
        {
            writer.Write(m_District);
        }

        public void Deserialize<TReader>(TReader reader) where TReader : IReader
        {
            reader.Read(out m_District);
        }
    }

    // On a service building: which group its ServiceDistrict buffer is managed by.
    // Enableable so toggling a building's assignment flips a bit instead of triggering an ECS archetype move.
    // Disabled == unassigned; queries over this type exclude disabled entities by default
    public struct DistrictGroupAssignment : IComponentData, IEnableableComponent, IQueryTypeParameter, ISerializable
    {
        public Entity m_Group;

        public DistrictGroupAssignment(Entity group)
        {
            m_Group = group;
        }

        public void Serialize<TWriter>(TWriter writer) where TWriter : IWriter
        {
            writer.Write(m_Group);
        }

        public void Deserialize<TReader>(TReader reader) where TReader : IReader
        {
            reader.Read(out m_Group);
        }
    }
}
