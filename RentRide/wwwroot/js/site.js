$(document).ready(function () {
    if ($("#recent-users-content").length) {
        $.get("/Admin/RecentUsers")
            .done(function (data) {
                $("#recent-users-content").html(data);
            })
            .fail(function () {
                $("#recent-users-content").html("<p class=\"text-danger\">Could not load recent accounts.</p>");
            });
    }

    const carContent = $("#admin-cars-content, #member-cars-content");
    if (carContent.length) {
        $.get("/Fleet/AvailableCars")
            .done(function (data) {
                carContent.html(data);
            })
            .fail(function () {
                carContent.html("<p class=\"text-danger\">Could not load the fleet.</p>");
            });
    }

    $(`[data-booking-form]`).on("submit", function (event) {
        event.preventDefault();
        const form = $(this);
        const submitButton = form.find("button[type='submit']");
        const error = $(`[data-booking-error]`);
        error.addClass("d-none").text("");
        submitButton.prop("disabled", true);

        $.ajax({
            url: form.attr("action"),
            method: "POST",
            data: form.serialize()
        }).done(function (response) {
            window.location.assign(response.redirectUrl);
        }).fail(function (xhr) {
            error.text(xhr.responseJSON?.message || "The booking request could not be submitted. Please try again.").removeClass("d-none");
        }).always(function () {
            submitButton.prop("disabled", false);
        });
    });

    $(`[data-booking-cancel]`).on("submit", function (event) {
        event.preventDefault();
        const form = $(this);
        if (!window.confirm("Cancel this booking request?")) {
            return;
        }

        $.ajax({ url: form.attr("action"), method: "POST", data: form.serialize() })
            .done(function () {
                form.closest("tr").fadeOut(200, function () { $(this).remove(); });
            })
            .fail(function (xhr) {
                $(`[data-booking-error]`).text(xhr.responseJSON?.message || "The booking could not be cancelled.").removeClass("d-none");
            });
    });

    $(`[data-booking-status-form]`).on("submit", function (event) {
        event.preventDefault();
        const form = $(this);
        const button = form.find("button[type='submit']");
        button.prop("disabled", true);

        $.ajax({ url: form.attr("action"), method: "POST", data: form.serialize() })
            .done(function (response) {
                const row = form.closest("tr");
                row.find("[data-booking-status]").html(`<span class=\"badge text-bg-secondary\">${response.status}</span>`);
                row.find("[data-booking-status-form]").remove();
            })
            .fail(function (xhr) {
                $(`[data-booking-error]`).text(xhr.responseJSON?.message || "The booking status could not be updated.").removeClass("d-none");
                button.prop("disabled", false);
            });
    });

    $(`[data-notification-close]`).on("click", function () {
        $("#notification-toast").fadeOut(150);
    });

    if ($("#notification-toast").length && window.signalR) {
        const connection = new signalR.HubConnectionBuilder()
            .withUrl("/notificationsHub")
            .withAutomaticReconnect()
            .build();

        connection.on("ReceiveNotification", function (notification) {
            if (notification.bookingId && notification.status) {
                const row = $("#booking-" + Number(notification.bookingId));
                const statusCell = row.find("[data-booking-status]");
                const statusClasses = {
                    Approved: "text-bg-success",
                    Declined: "text-bg-danger",
                    Cancelled: "text-bg-secondary",
                    Pending: "text-bg-warning"
                };

                if (statusCell.length && statusClasses[notification.status]) {
                    const badge = $("<span>")
                        .addClass("badge")
                        .addClass(statusClasses[notification.status])
                        .text(notification.status);
                    statusCell.empty().append(badge);

                    if (notification.status === "Declined") {
                        row.find("[data-booking-cancel]").remove();
                    }
                }
            }

            const toast = $("#notification-toast");
            toast.find("[data-notification-title]").text(notification.title || "RentRide update");
            toast.find("[data-notification-message]").text(notification.message || "You have a new update.");
            if (notification.url) {
                toast.find("[data-notification-link]").attr("href", notification.url).show();
            } else {
                toast.find("[data-notification-link]").hide();
            }
            toast.stop(true, true).fadeIn(180);
        });

        connection.start().catch(function (error) {
            console.error("Could not connect to RentRide notifications.", error);
        });
    }
});
