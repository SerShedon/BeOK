## ADDED Requirements

### Requirement: Two supported interfaces
SPA SHALL keep the classic interface at ?ui=v1 and expose the RPG interface by default and at ?ui=v2. Each interface links to the other, retaining the demo profile. Both use the same authentication, journal, week, assessments and plan.

#### Scenario: Switch without losing records
- **WHEN** the owner creates a journal entry in either interface and switches versions
- **THEN** the entry is visible in both. Switching back to V2 restores the saved daily survey.

#### Scenario: Explicit classic mode
- **WHEN** the user opens V1
- **THEN** daily state endpoints are not required and the existing Today flow works without an RPG survey.
