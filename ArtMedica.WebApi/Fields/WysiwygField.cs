using ArtMedica.WebApi.Abstractions;
using Microsoft.AspNetCore.Html;

public sealed class WysiwygField : FieldBase
{
    public int Height { get; init; } = 300;

    /// <summary>
    /// URL endpoint'а загрузки изображений (multipart/form-data, поле "file").
    /// Endpoint должен вернуть JSON вида: { "url": "https://.../image.png" }
    /// </summary>
    public string ImageUploadUrl { get; init; } = "/admin/media/upload";

    /// <summary>Включать ли кнопку загрузки изображений и обработку drag&amp;drop/paste.</summary>
    public bool EnableImages { get; init; } = true;

    public override Task<IHtmlContent> RenderAsync(AdminFieldRenderContext context)
    {
        var def  = context.Definition;
        var name = Encode(def.Name);

        var encodedValue = System.Net.WebUtility.HtmlEncode(
            context.Value?.ToString() ?? "");

        var errorHtml = context.Error is null
            ? ""
            : $"<div class=\"text-danger\">{Encode(context.Error)}</div>";

        var toolbarJson = EnableImages
            ? "[[{'header':[1,2,3,false]}],['bold','italic','underline','strike'],[{'list':'ordered'},{'list':'bullet'}],['blockquote','code-block'],['link','image'],['clean']]"
            : "[[{'header':[1,2,3,false]}],['bold','italic','underline','strike'],[{'list':'ordered'},{'list':'bullet'}],['blockquote','code-block'],['link'],['clean']]";

        var uploadScript = EnableImages ? BuildImageUploadScript(ImageUploadUrl) : "";

        var html = $$"""
<div class="mb-3">
    <label class="form-label" for="{{name}}">{{Encode(def.Label)}}</label>

    <textarea
        id="{{name}}"
        name="{{name}}"
        class="form-control wysiwyg-editor"
        style="display:none;"
        placeholder="{{Encode(def.Placeholder)}}"
        {{(def.Required ? "required" : "")}}
        {{(def.ReadOnly ? "readonly" : "")}}
    >{{encodedValue}}</textarea>

    <div id="{{name}}_editor"
         class="wysiwyg-container"
         style="height: {{Height}}px;"></div>

    {{errorHtml}}
</div>
<script>
    (function() {
        var textarea = document.getElementById('{{name}}');
        if (!textarea || textarea.dataset.quillInitialized) return;

        var quill = new Quill('#{{name}}_editor', {
            theme: 'snow',
            modules: {
                toolbar: {{toolbarJson}},
                clipboard: { matchVisual: false }
            }
        });

        if (textarea.value) {
            quill.clipboard.dangerouslyPasteHTML(textarea.value);
        }
{{uploadScript}}
        var form = textarea.closest('form');
        if (form) {
            form.addEventListener('submit', function() {
                textarea.value = quill.root.innerHTML;
            });
        }

        textarea.dataset.quillInitialized = 'true';
    })();
</script>
""";
        return Task.FromResult<IHtmlContent>(new HtmlString(html));
    }

    private static string BuildImageUploadScript(string uploadUrl)
    {
        // Плейсхолдер %%UPLOAD_URL%%, чтобы не путаться с { } внутри JS.
        var template = """
        // ── Загрузка изображений ──
        async function uploadImage(file) {
            var fd = new FormData();
            fd.append('file', file);
            var resp = await fetch('%%UPLOAD_URL%%', {
                method: 'POST',
                body: fd,
                credentials: 'same-origin'
            });
            if (!resp.ok) {
                throw new Error('Не удалось загрузить изображение (' + resp.status + ')');
            }
            var data = await resp.json();
            if (!data || !data.url) {
                throw new Error('Сервер не вернул URL изображения');
            }
            return data.url;
        }

        function insertImage(url) {
            var range = quill.getSelection(true) || { index: quill.getLength(), length: 0 };
            quill.insertEmbed(range.index, 'image', url, 'user');
            quill.setSelection(range.index + 1, 0);
        }

        // Кнопка "image" на тулбаре
        var toolbar = quill.getModule('toolbar');
        if (toolbar) {
            toolbar.addHandler('image', function() {
                var input = document.createElement('input');
                input.setAttribute('type', 'file');
                input.setAttribute('accept', 'image/*');
                input.addEventListener('change', async function() {
                    var file = input.files && input.files[0];
                    if (!file) return;
                    try {
                        var url = await uploadImage(file);
                        insertImage(url);
                    } catch (err) {
                        alert(err.message || 'Ошибка загрузки изображения');
                    }
                });
                input.click();
            });
        }

        // Drag & drop файлов в редактор
        quill.root.addEventListener('drop', async function(e) {
            var files = e.dataTransfer && e.dataTransfer.files;
            if (!files || !files.length) return;
            var images = Array.prototype.slice.call(files).filter(function(f) {
                return f.type && f.type.indexOf('image/') === 0;
            });
            if (!images.length) return;
            e.preventDefault();
            for (var i = 0; i < images.length; i++) {
                try {
                    var url = await uploadImage(images[i]);
                    insertImage(url);
                } catch (err) {
                    alert(err.message || 'Ошибка загрузки изображения');
                }
            }
        }, true);

        // Ctrl+V / Cmd+V со скриншотом или скопированной картинкой
        quill.root.addEventListener('paste', async function(e) {
            var items = e.clipboardData && e.clipboardData.items;
            if (!items) return;
            for (var i = 0; i < items.length; i++) {
                if (items[i].type && items[i].type.indexOf('image/') === 0) {
                    e.preventDefault();
                    var file = items[i].getAsFile();
                    if (!file) continue;
                    try {
                        var url = await uploadImage(file);
                        insertImage(url);
                    } catch (err) {
                        alert(err.message || 'Ошибка загрузки изображения');
                    }
                }
            }
        }, true);
        """;

        // Экранируем возможные кавычки и бэкслеши в URL
        var safeUrl = uploadUrl.Replace("\\", "\\\\").Replace("'", "\\'");
        return template.Replace("%%UPLOAD_URL%%", safeUrl);
    }
}