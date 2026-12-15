# Test plan NODALY-STP-002

All 35 existing test methods retained. Runtime status: NOT RUN. UI checks do not replace exact database assertions; the original suite does not implement all read-only EF checks required by section 8. F05 archive/reactivate uses Admin because final ClinicController has no PatientToggle action.

| Case | Method | File |
|---|---|---|
| TC-01 / FR-01 | `TC01_PatientRequestsAnAvailableSlot` | `Tests/F01_AppointmentBooking/AppointmentBookingTests.cs` |
| TC-02 / FR-02 | `TC02_RejectAStaleOccupiedSlot` | `Tests/F01_AppointmentBooking/AppointmentBookingTests.cs` |
| TC-03 / FR-03 | `TC03_ImmediatelyApprovedWalkInBooking` | `Tests/F01_AppointmentBooking/AppointmentBookingTests.cs` |
| TC-04 / FR-04 | `TC04_RejectWhitespaceOnlyVisitReason` | `Tests/F01_AppointmentBooking/AppointmentBookingTests.cs` |
| TC-05 / FR-05 | `TC05_AcceptA500CharacterReason` | `Tests/F01_AppointmentBooking/AppointmentBookingTests.cs` |
| TC-06 / FR-06 | `TC06_ApproveAPendingRequest` | `Tests/F02_AppointmentStatusAndRescheduling/AppointmentStatusAndReschedulingTests.cs` |
| TC-07 / FR-07 | `TC07_CancelApprovedAppointmentAsPatient` | `Tests/F02_AppointmentStatusAndRescheduling/AppointmentStatusAndReschedulingTests.cs` |
| TC-08 / FR-08 | `TC08_RescheduleApprovedAppointment` | `Tests/F02_AppointmentStatusAndRescheduling/AppointmentStatusAndReschedulingTests.cs` |
| TC-09 / FR-09 | `TC09_RejectReschedulingIntoNewlyOccupiedSlot` | `Tests/F02_AppointmentStatusAndRescheduling/AppointmentStatusAndReschedulingTests.cs` |
| TC-10 / FR-10 | `TC10_RejectApprovalOfACancelledAppointment` | `Tests/F02_AppointmentStatusAndRescheduling/AppointmentStatusAndReschedulingTests.cs` |
| TC-11 / FR-11 | `TC11_CreateRecurringWeeklyAvailability` | `Tests/F03_DoctorScheduleManagement/DoctorScheduleManagementTests.cs` |
| TC-12 / FR-12 | `TC12_RejectOverlappingAvailability` | `Tests/F03_DoctorScheduleManagement/DoctorScheduleManagementTests.cs` |
| TC-13 / FR-13 | `TC13_RejectEqualStartAndEndTimes` | `Tests/F03_DoctorScheduleManagement/DoctorScheduleManagementTests.cs` |
| TC-14 / FR-14 | `TC14_GenerateOnlyCompleteAppointmentSlots` | `Tests/F03_DoctorScheduleManagement/DoctorScheduleManagementTests.cs` |
| TC-15 / FR-15 | `TC15_RemoveWeeklyAvailability` | `Tests/F03_DoctorScheduleManagement/DoctorScheduleManagementTests.cs` |
| TC-16 / FR-16 | `TC16_CreateConsultationRecord` | `Tests/F04_ConsultationRecordManagement/ConsultationRecordManagementTests.cs` |
| TC-17 / FR-17 | `TC17_EditConsultationNotesWithoutDuplication` | `Tests/F04_ConsultationRecordManagement/ConsultationRecordManagementTests.cs` |
| TC-18 / FR-18 | `TC18_RejectBlankConsultationDiagnosis` | `Tests/F04_ConsultationRecordManagement/ConsultationRecordManagementTests.cs` |
| TC-19 / FR-19 | `TC19_RequireSavedRecordBeforeCompletion` | `Tests/F04_ConsultationRecordManagement/ConsultationRecordManagementTests.cs` |
| TC-20 / FR-20 | `TC20_RestrictRecordsToOwningPatient` | `Tests/F04_ConsultationRecordManagement/ConsultationRecordManagementTests.cs` |
| TC-21 / FR-21 | `TC21_CreatePatientRecord` | `Tests/F05_PatientRecordManagement/PatientRecordManagementTests.cs` |
| TC-22 / FR-22 | `TC22_RejectDuplicatePatientEmail` | `Tests/F05_PatientRecordManagement/PatientRecordManagementTests.cs` |
| TC-23 / FR-23 | `TC23_EditPatientProfile` | `Tests/F05_PatientRecordManagement/PatientRecordManagementTests.cs` |
| TC-24 / FR-24 | `TC24_DeactivatePatientWithoutDeletingHistory` | `Tests/F05_PatientRecordManagement/PatientRecordManagementTests.cs` |
| TC-25 / FR-25 | `TC25_ReactivatePatient` | `Tests/F05_PatientRecordManagement/PatientRecordManagementTests.cs` |
| TC-26 / FR-26 | `TC26_FilterAppointmentsByStatus` | `Tests/F06_AppointmentTrackingAndMonitoring/AppointmentTrackingAndMonitoringTests.cs` |
| TC-27 / FR-27 | `TC27_SearchClinicAppointmentsWithinStatusFilter` | `Tests/F06_AppointmentTrackingAndMonitoring/AppointmentTrackingAndMonitoringTests.cs` |
| TC-28 / FR-28 | `TC28_FilterDoctorAppointmentHistory` | `Tests/F06_AppointmentTrackingAndMonitoring/AppointmentTrackingAndMonitoringTests.cs` |
| TC-29 / FR-29 | `TC29_MonitorBookingsFromToday` | `Tests/F06_AppointmentTrackingAndMonitoring/AppointmentTrackingAndMonitoringTests.cs` |
| TC-30 / FR-30 | `TC30_CalculateDoctorWorkloadAndPatientTotals` | `Tests/F06_AppointmentTrackingAndMonitoring/AppointmentTrackingAndMonitoringTests.cs` |
| TC-31 / FR-31 | `TC31_RecordAppointmentApprovalInAuditTrail` | `Tests/F07_ActivityLogAndAuditTrailManagement/ActivityLogAndAuditTrailManagementTests.cs` |
| TC-32 / FR-32 | `TC32_DoNotLogRejectedApprovalAsSuccessful` | `Tests/F07_ActivityLogAndAuditTrailManagement/ActivityLogAndAuditTrailManagementTests.cs` |
| TC-33 / FR-33 | `TC33_LogConsultationChangesWithoutClinicalContent` | `Tests/F07_ActivityLogAndAuditTrailManagement/ActivityLogAndAuditTrailManagementTests.cs` |
| TC-34 / FR-34 | `TC34_SearchAuditEntriesByActionOrActorEmail` | `Tests/F07_ActivityLogAndAuditTrailManagement/ActivityLogAndAuditTrailManagementTests.cs` |
| TC-35 / FR-35 | `TC35_PaginateAuditRecordsAt50EntryBoundary` | `Tests/F07_ActivityLogAndAuditTrailManagement/ActivityLogAndAuditTrailManagementTests.cs` |