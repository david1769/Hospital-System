
window.calendarFilters = {
    doctorId: "",
    departmentId: ""
};

window.updateCalendarFilters = function (doctorId, departmentId) {
    window.calendarFilters.doctorId = doctorId || "";
    window.calendarFilters.departmentId = departmentId || "";

    console.log("Filters updated:", window.calendarFilters);

    if (window.FullCalendarInstance) {
        window.FullCalendarInstance.refetchEvents();
    }
};

window.initFullCalendar = function (dotNetHelper, apiBase) {
    console.log("initFullCalendar called");

    function tryInit() {
        const calendarEl = document.getElementById('calendar');

        if (!calendarEl || !calendarEl.isConnected) {
            console.log("Calendar element not ready – retrying");
            setTimeout(tryInit, 100);
            return;
        }

        const calendar = new FullCalendar.Calendar(calendarEl, {
            initialView: 'timeGridWeek',

            headerToolbar: {
                left: 'prev,next today',
                center: 'title',
                right: 'dayGridMonth,timeGridWeek,timeGridDay'
            },

            height: 'auto',
            slotMinTime: '07:00:00',
            slotMaxTime: '19:00:00',
            editable: true,
            selectable: true,

            events: function (fetchInfo, successCallback, failureCallback) {

                console.log("Fetching appointments through Blazor...");

                const doctorId = window.calendarFilters.doctorId;
                const departmentId = window.calendarFilters.departmentId;

                // Ask Blazor to retrieve appointments
                // AuthorizedClient will attach the JWT token.
                dotNetHelper.invokeMethodAsync(
                    'GetAppointments',
                    fetchInfo.start.toISOString(),
                    fetchInfo.end.toISOString(),
                    doctorId,
                    departmentId
                )
                .then(data => {

                    console.log("Raw API data:", data);

                    let items = [];

                    if (Array.isArray(data)) {
                        items = data;
                    }
                    else if (data && data.data) {
                        items = data.data;
                    }
                    else if (data && data.Data) {
                        items = data.Data;
                    }

                    console.log(`Found ${items.length} appointments`);

                    const events = items.map(a => {

                        const id = a.id ?? a.Id;

                        let title = a.title ?? a.Title;

                        if (!title) {
                            const patient = a.patientName ?? a.PatientName ?? '';
                            const doctor = a.doctorName ?? a.DoctorName ?? '';

                            title = patient && doctor
                                ? `${patient} - ${doctor}`
                                : (patient || doctor || 'Appointment');
                        }

                        const startRaw =
                            a.start ??
                            a.Start ??
                            a.appointmentDate ??
                            a.AppointmentDate;

                        const start = startRaw
                            ? new Date(startRaw).toISOString()
                            : null;

                        return {
                            id: id,
                            title: title,
                            start: start,
                            backgroundColor: a.backgroundColor || "#3788d8",

                            extendedProps: a.extendedProps || {
                                patientName: a.patientName ?? a.PatientName,
                                doctorName: a.doctorName ?? a.DoctorName,
                                notes: a.notes ?? a.Notes,
                                followUpRequired:
                                    a.followUpRequired ?? a.FollowUpRequired
                            }
                        };
                    });

                    console.log("Final calendar events:", events);

                    successCallback(events);
                })
                .catch(err => {
                    console.error("Failed to load appointments:", err);
                    failureCallback(err);
                });
            },

            eventClick: (info) =>
                dotNetHelper.invokeMethodAsync(
                    'OnEventClick',
                    info.event.id
                ),

            dateClick: (info) =>
                dotNetHelper.invokeMethodAsync(
                    'OnDateClick',
                    info.dateStr
                )
        });

        window.FullCalendarInstance = calendar;

        window.addCalendarEvent = function (evt) {
            if (window.FullCalendarInstance) {
                console.log("Event added:", evt);
                window.FullCalendarInstance.refetchEvents();
            }
        };

        window.refetchCalendar = function () {
            if (window.FullCalendarInstance) {
                window.FullCalendarInstance.refetchEvents();
            }
        };

        window.showDialog = (dialogElement) =>
            dialogElement?.showModal();

        window.closeDialog = (dialogElement) =>
            dialogElement?.close();

        calendar.render();

        console.log("Calendar rendered");
    }

    tryInit();
};
