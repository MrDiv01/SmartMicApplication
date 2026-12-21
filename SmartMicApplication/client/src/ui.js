import Swal from "sweetalert2";

export const swal = Swal.mixin({
  background: "#12141c",
  color: "#f5f7fb",
  buttonsStyling: false,
  reverseButtons: true,
  customClass: {
    popup: "sm-swal",
    title: "sm-swal-title",
    htmlContainer: "sm-swal-text",
    confirmButton: "btn btn-primary",
    cancelButton: "btn btn-ghost",
    actions: "sm-swal-actions",
    icon: "sm-swal-icon",
  },
});

export function ok(title, text) {
  return swal.fire({ title, text, icon: "success", confirmButtonText: "Tamam" });
}

export function fail(text, title = "Olmadi") {
  return swal.fire({ title, text, icon: "error", confirmButtonText: "Bağla" });
}

export async function ask(title, text, confirm = "Bəli") {
  const result = await swal.fire({
    title,
    text,
    icon: "warning",
    showCancelButton: true,
    confirmButtonText: confirm,
    cancelButtonText: "İmtina",
  });
  return result.isConfirmed;
}
