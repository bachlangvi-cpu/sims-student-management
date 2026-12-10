const accountRole = document.querySelector("[data-account-role]");
const studentFields = document.querySelectorAll("[data-student-field]");

function showStudentFields() {
    const creatingStudent = accountRole.value === "Student";
    for (const field of studentFields) {
        field.hidden = !creatingStudent;
        field.querySelector("input").disabled = !creatingStudent;
    }
}

accountRole.addEventListener("change", showStudentFields);
showStudentFields();
