import type { FormEvent, ReactNode } from 'react';
import { useNavigate } from 'react-router';
import { getErrorMessage, getProblem } from '../../api/errors';
import { useCreateProductMutation, useGetCategoriesQuery } from '../../api/shopApi';
import { ErrorMessage } from '../../components/ErrorMessage';

/**
 * Creates a product (US-04). The browser only checks that required fields are filled in; the rules live
 * in the API's validator, and its messages are shown next to the fields.
 */
export function ProductForm() {
  const navigate = useNavigate();
  const { data: categories, isError: categoriesFailed } = useGetCategoriesQuery();
  const [createProduct, { error, isLoading }] = useCreateProductMutation();

  const problem = getProblem(error);
  const fieldErrors: Record<string, string[] | undefined> = { ...problem?.errors };
  if (problem?.code === 'duplicate_sku') {
    fieldErrors.sku = ['This SKU is already used by another product.'];
  }
  const hasFieldErrors = Object.keys(fieldErrors).length > 0;

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();

    // The inputs keep their own values; we read them once, here. No useState per field.
    const form = new FormData(event.currentTarget);
    const text = (name: string) => String(form.get(name) ?? '').trim();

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
      <form className="form" onSubmit={(event) => void handleSubmit(event)}>
        <Field name="sku" label="SKU" errors={fieldErrors.sku}>
          <input {...controlProps('sku')} required />
        </Field>
        <Field name="name" label="Name" errors={fieldErrors.name}>
          <input {...controlProps('name')} required />
        </Field>
        <Field name="description" label="Description (optional)" errors={fieldErrors.description}>
          <textarea {...controlProps('description')} rows={3} />
        </Field>
        <Field name="price" label="Price (₹)" errors={fieldErrors.price}>
          <input {...controlProps('price')} type="number" step="any" required />
        </Field>
        <Field name="stockQuantity" label="Stock quantity" errors={fieldErrors.stockQuantity}>
          <input {...controlProps('stockQuantity')} type="number" step="1" required />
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
        <Field name="imageUrl" label="Image URL (optional)" errors={fieldErrors.imageUrl}>
          <input {...controlProps('imageUrl')} />
        </Field>
        <button type="submit" className="button" disabled={isLoading}>
          {isLoading ? 'Saving...' : 'Create product'}
        </button>
      </form>
    </>
  );
}

type FieldProps = {
  name: string;
  label: string;
  errors: string[] | undefined;
  children: ReactNode;
};

function Field({ name, label, errors, children }: FieldProps) {
  return (
    <div className="field">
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
