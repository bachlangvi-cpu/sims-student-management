const attendanceForm = document.getElementById("attendance-form");
const attendanceRow = document.getElementById("attendance-row");
const attendanceDate = document.getElementById("attendance-date");
const attendanceSlot = document.getElementById("attendance-slot");
const attendanceStatus = document.getElementById("attendance-status");
const attendanceActions = attendanceForm.querySelectorAll("[name=present]");
let attendanceRequest;

function updateAttendanceActions() {
    for (const button of attendanceActions) button.disabled = attendanceSlot.disabled || !attendanceSlot.value;
}

async function loadAttendanceSlots() {
    attendanceRequest?.abort();
    const [sectionId = "", studentCode = ""] = attendanceRow.value.split("|");
    document.getElementById("attendance-section").value = sectionId;
    document.getElementById("attendance-student").value = studentCode;
    attendanceSlot.disabled = true;
    attendanceSlot.replaceChildren(new Option("Select a scheduled time slot", ""));
    updateAttendanceActions();
    attendanceStatus.textContent = "";
    if (!sectionId || !studentCode || !attendanceDate.value || !attendanceDate.validity.valid) return;

    const request = new AbortController();
    attendanceRequest = request;
    const url = new URL(attendanceForm.dataset.slotsUrl, window.location.href);
    url.search = new URLSearchParams({ sectionId, studentCode, date: attendanceDate.value });
    attendanceStatus.textContent = "Loading scheduled time slots…";
    try {
        const response = await fetch(url, { signal: request.signal });
        if (!response.ok || response.redirected) throw new Error("Cannot load attendance slots.");
        const { slots, message } = await response.json();
        if (request.signal.aborted) return;
        for (const { slot, room } of slots) attendanceSlot.add(new Option(`Slot ${slot} · Room ${room}`, slot));
        attendanceSlot.disabled = slots.length === 0;
        if (slots.length === 1) attendanceSlot.value = slots[0].slot;
        attendanceStatus.textContent = message ?? "";
    } catch {
        if (!request.signal.aborted) attendanceStatus.textContent = "Could not load time slots. Select the date or student again to retry.";
    }
    updateAttendanceActions();
}

attendanceRow.addEventListener("change", loadAttendanceSlots);
attendanceDate.addEventListener("change", loadAttendanceSlots);
attendanceSlot.addEventListener("change", updateAttendanceActions);
loadAttendanceSlots();
