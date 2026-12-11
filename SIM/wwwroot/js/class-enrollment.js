const enrollmentDialog = document.getElementById("class-enrollment");
const classId = document.getElementById("enrollment-class");
const className = document.getElementById("enrollment-class-name");
const studentSelect = document.getElementById("enrollment-student");
const enrollmentStatus = document.getElementById("enrollment-status");
const enrollmentSubmit = enrollmentDialog.querySelector('button[type="submit"]');
let candidateRequest;

async function loadEnrollmentCandidates() {
    candidateRequest?.abort();
    studentSelect.replaceChildren(new Option("Chọn sinh viên", ""));
    studentSelect.disabled = true;
    enrollmentSubmit.disabled = true;

    const request = new AbortController();
    candidateRequest = request;
    const url = new URL(enrollmentDialog.dataset.candidatesUrl, window.location.href);
    url.searchParams.set("id", classId.value);
    enrollmentStatus.textContent = "Đang tải danh sách sinh viên…";

    try {
        const response = await fetch(url, { signal: request.signal });
        if (!response.ok || response.redirected) throw new Error("Cannot load enrollment candidates.");
        const { students, message } = await response.json();
        if (request.signal.aborted || !enrollmentDialog.open) return;

        for (const student of students) {
            studentSelect.add(new Option(student.code + " – " + student.fullName, student.code));
        }
        studentSelect.disabled = students.length === 0 || Boolean(message);
        if (!studentSelect.disabled && enrollmentDialog.contains(document.activeElement)) studentSelect.focus();
        enrollmentStatus.textContent = message ?? "";
    } catch {
        if (!request.signal.aborted && enrollmentDialog.open) {
            enrollmentStatus.textContent = "Không tải được danh sách sinh viên. Hãy mở lại hộp thoại để thử lại.";
        }
    }
}

for (const button of document.querySelectorAll("[data-open-enrollment]")) {
    button.addEventListener("click", () => {
        classId.value = button.dataset.sectionId;
        className.textContent = button.dataset.sectionName;
        enrollmentDialog.showModal();
        loadEnrollmentCandidates();
    });
}

for (const button of enrollmentDialog.querySelectorAll("[data-close-enrollment]")) {
    button.addEventListener("click", () => enrollmentDialog.close());
}

studentSelect.addEventListener("change", () => {
    enrollmentSubmit.disabled = !studentSelect.value;
});
