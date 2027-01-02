import { useState, type FormEvent, type ReactNode } from 'react';
import { useNavigate } from 'react-router';
import { getErrorMessage, getProblem } from '../../api/errors';
import { useCreateProductMutation, useGetCategoriesQuery } from '../../api/shopApi';
import { ErrorMessage } from '../../components/ErrorMessage';
import { Money } from '../../components/Money';
import { ProductImage } from '../../components/ProductImage';

const emptyPreview = { name: '', price: 0, categoryId: '', imageUrl: '' };

/**
 * Creates a product (US-04). The browser only checks that required fields are filled in; the rules live
 * in the API's validator, and its messages are shown next to the fields.
 */
export function ProductForm() {
  const navigate = useNavigate();
  const { data: categories, isError: categoriesFailed } = useGetCategoriesQuery();
  const [createProduct, { error, isLoading }] = useCreateProductMutation();

  const [preview, setPreview] = useState(emptyPreview);
  const previewCategory = categories?.find(({ id }) => id === preview.categoryId)?.name;

  const problem = getProblem(error);
  const fieldErrors: Record<string, string[] | undefined> = { ...problem?.errors };
  if (problem?.code === 'duplicate_sku') {
    fieldErrors.sku = ['This SKU is already used by another product.'];
  }
  const hasFieldErrors = Object.keys(fieldErrors).length > 0;

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    const text = readForm(event.currentTarget);

    const result = await createProduct({
      createProductRequest: {
        sku: text('sku'),
        name: text('name'),
        description: text('description') || null,
        price: Number(text('price')),
        stockQuantity: Number(text('stockQuantity')),
        categoryId: text('categoryId'),
        imageUrl: text('imageUrl') || null,
      },
    });

    if (result.data) {
      void navigate('/?sort=newest'); // the new product is first in this list
    }
  }

  /** Attributes every control needs, including the link to its error for screen readers. */
  function controlProps(name: string) {
    const hasError = fieldErrors[name] !== undefined;
    return {
      id: name,
      name,
      'aria-invalid': hasError,
      'aria-describedby': hasError ? `${name}-error` : undefined,
    };
  }

  return (
    <>
      <h1>New product</h1>
      {error && !hasFieldErrors && <ErrorMessage message={getErrorMessage(error)} />}
      {categoriesFailed && <ErrorMessage message="Categories could not be loaded." />}
      <div className="with-summary">
        <form
          className="panel form"
          onChange={(event) => setPreview(readPreview(event.currentTarget))}
          onSubmit={(event) => void handleSubmit(event)}
        >
          <h2>Details</h2>
          <Field name="name" label="Name" errors={fieldErrors.name}>
            <input {...controlProps('name')} required />
          </Field>
          <Field name="sku" label="SKU" errors={fieldErrors.sku}>
            <input {...controlProps('sku')} placeholder="EL-MOUSE-002" required />
          </Field>
          <Field name="categoryId" label="Category" errors={fieldErrors.categoryId}>
            <select {...controlProps('categoryId')} required>
              <option value="">Choose a category</option>
              {categories?.map((category) => (
                <option key={category.id} value={category.id}>
                  {category.name}
                </option>
              ))}
            </select>
          </Field>
          <Field
            name="description"
            label="Description (optional)"
            errors={fieldErrors.description}
            wide
          >
            <textarea {...controlProps('description')} rows={3} />
          </Field>
          <h2>Price and stock</h2>
          <Field name="price" label="Price (₹)" errors={fieldErrors.price}>
            <input {...controlProps('price')} type="number" step="any" required />
          </Field>
          <Field name="stockQuantity" label="Stock quantity" errors={fieldErrors.stockQuantity}>
            <input {...controlProps('stockQuantity')} type="number" step="1" required />
          </Field>
          <h2>Photo</h2>
          <Field name="imageUrl" label="Image URL (optional)" errors={fieldErrors.imageUrl} wide>
            <input {...controlProps('imageUrl')} placeholder="https://..." />
          </Field>
          <button type="submit" className="button" disabled={isLoading}>
            {isLoading ? 'Saving...' : 'Create product'}
          </button>
        </form>
        <aside className="preview" aria-label="Preview">
          <h2>Preview</h2>
          <div className="product-card">
            <div className="product-card-photo">
              <ProductImage imageUrl={preview.imageUrl} categoryName={previewCategory} />
            </div>
            <div className="product-card-body">
              <p className="product-category">{previewCategory ?? 'Category'}</p>
              <p className="preview-name">{preview.name || 'Product name'}</p>
              <Money amount={preview.price} />
            </div>
          </div>
        </aside>
      </div>
    </>
  );
}

/** The inputs keep their own values; this reads them when we need them. No useState per field. */
function readForm(form: HTMLFormElement) {
  const data = new FormData(form);
  return (name: string) => String(data.get(name) ?? '').trim();
}

function readPreview(form: HTMLFormElement): typeof emptyPreview {
  const text = readForm(form);
  return {
    name: text('name'),
    price: Number(text('price')),
    categoryId: text('categoryId'),
    imageUrl: text('imageUrl'),
  };
}

type FieldProps = {
  name: string;
  label: string;
  errors: string[] | undefined;
  wide?: boolean;
  children: ReactNode;
};

function Field({ name, label, errors, wide = false, children }: FieldProps) {
  return (
    <div className={wide ? 'field field-wide' : 'field'}>
      <label htmlFor={name}>{label}</label>
      {children}
      {errors && (
        <p id={`${name}-error`} className="field-error">
          {errors.join(' ')}
        </p>
      )}
    </div>
  );
}
