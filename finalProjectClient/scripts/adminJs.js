
// Fetch users

$(document).ready(function () {
    $.get("https://localhost:7122/api/User", function (users) { 
        users.forEach(user => {
            const statusText = user.isActive ? "Active" : "Deactive";

            const row = `
            <tr>
                <td>${user.id}</td>
                <td>${user.username}</td>
                <td>${user.email}</td>
                <td>${statusText}</td>
                <td>
                    ${user.username.toLowerCase() !== "admin" ? `
                     <button class="status-btn" onclick="toggleUser(${user.id}, ${!user.isActive}, '${user.username}', '${user.email}', '${user.password}')">
                            Change Status
                        </button>` : ""}

                </td>
            </tr>`;
            $("#usersTableBody").append(row);
        });
    });
    $.get("https://localhost:7122/api/SavedArticles/admin/saved-today", function (data) { // כמות כתבות שנשמרו היום

        $("#totalCount").text(data.total);

        let rows = "";
        data.articles.forEach(function (item) {
            rows += `<tr>
                            <td>${item.title}</td>
                            <td>${item.count}</td>
                         </tr>`;
        });

        $("#articlesTable tbody").html(rows);
    });



     // Shows deleted articles

    $("#show-deleted-btn").on("click", function () {
        $.get("https://localhost:7122/api/Article/deleted", function (articles) {
            const container = $("#deleted-articles-container");
            container.empty();

            if (articles.length === 0) {
                container.append("<p>No deleted articles.</p>");
                return;
            }

            articles.forEach(article => {
                const card = $(`
                <div class="article-card" data-id="${article.id}">
                    <h3>${article.title}</h3>
                    <button class="restore-btn">Restore</button>
                </div>
            `);
                container.append(card);
            });
        }).fail(function (xhr, status, error) {
            console.error("Server request error:", status, error);
        });
    });

    //Restore deleted articles

    $(document).on("click", ".restore-btn", function () {
        const articleId = $(this).closest(".article-card").data("id");

        $.ajax({
            url: `https://localhost:7122/api/Article/restore/${articleId}`,
            type: "PUT",
            success: function () {
                alert(" The article has been restored.!");
                $(`.article-card[data-id='${articleId}']`).remove();
            },
            error: function () {
                alert("Error retrieving article");

            }
        });
    });

    //add comment window
   
    $("#add-article-btn").on("click", function () {
        $("#add-article-modal").show();
    });
    $(document).on("keydown", function (e) {
        if (e.key === "Escape") {
            $("#add-article-modal").hide();
        }
    });

    
    // add article form
    $("#addArticleForm").on("submit", function (e) {
        e.preventDefault();

        const article = {
            title: $("#titleTB").val(),
            description: $("#descriptionTB").val(),
            url: $("#urlTB").val(),
            urlToImage: $("#imageTB").val(),
            publishedAt: $("#publishedAtTB").val(),
            source: { name: $("#sourceTB").val() },
            content: $("#contentTB").val(),
            author: $("#authorTB").val()
        };

        $.ajax({
            url: "https://localhost:7122/api/Article",
            type: "POST",
            contentType: "application/json",
            data: JSON.stringify(article),
            success: function () {
                alert(" Article added successfully");
                $("#addArticleForm")[0].reset();
                $("#add-article-modal").hide();
            },
            error: function () {
                alert(" Failed to add article");
            }
        });
    });


    

            
  });



// עדכון סטאטוס למשתמש
function toggleUser(id, newStatus, username, email, password) { 
    $.ajax({
        url: "https://localhost:7122/api/User/" + id + "/status",
        type: "PUT",
        contentType: "application/json",
        data: JSON.stringify({
            Id: id,
            Username: username,
            Email: email,
            Password: password,
            IsActive: newStatus
        }),
        success: function () {
            alert("Status updated");
            location.reload();
        },
        error: function () {
            alert("Error updating user");
        }
    });
}
// כמות כניסות יומית
$.get("https://localhost:7122/api/User/logins/today", function (count) {  
    $("#login-count").text(count);
});

// כמות משיכות 
function getPullCount() {
    $.get("https://localhost:7122/api/Article/pull-count", function (data) { 
        $("#pull-count-result").text("✅ Pull count: " + data);
    }).fail(function () {
        $("#pull-count-result").text("❌ Error loading data.");
    });
}



// כפתור דיווחים הצגת הדיווח וסיבה

$("#loadReportsBtn").click(function () {
    db.collection("SharedArticles")
        .where("reported", "==", true)
        .get()
        .then(snapshot => {
            if (snapshot.empty) {
                $("#reportsTableContainer").html("<p>No reports at the moment.</p>");
                return;
            }

            let table = `
        <table border="1" cellpadding="10">
          <thead>
            <tr>
              <th>Username</th>
              <th>Title</th>
              <th>Report Reason</th>
              <th>Status</th>
            </tr>
          </thead>
          <tbody>
      `;

            snapshot.forEach(doc => {
                const data = doc.data();
                const status = data.reportHandled ? "✅ Handled" : "❌ Not handled";
                table += `
          <tr data-id="${doc.id}">
            <td>${data.sharedBy}</td>
            <td>${data.title}</td>
            <td>${data.reportReason || "-"}</td>
            <td>
              <button class="toggle-status-btn">${status}</button>
            </td>
          </tr>
        `;
            });

            table += "</tbody></table>";
            $("#reportsTableContainer").html(table);
        })
        .catch(err => {
            console.error("Error loading reports", err);
        });
});

//שנה את המצב מטופל ללא טופל 
$(document).on("click", ".toggle-status-btn", function () {
    const row = $(this).closest("tr");
    const docId = row.data("id");
    const button = $(this);
    const isHandled = button.text().includes("✅");

    const newStatus = !isHandled;

    db.collection("SharedArticles").doc(docId).update({
        reportHandled: newStatus
    }).then(() => {
        button.text(newStatus ? "✅ Handled" : "❌ Not handled");

        if (newStatus) {
            button.addClass("handled");
        } else {
            button.removeClass("handled");
        }
    }).catch(err => {
        console.error("Error updating report status", err);
        alert("Update failed");
    });
});



